using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ParentalControl.Interfaces;
using System.Drawing;
using System.Drawing.Imaging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace ParentalControl.TelegramUI
{
    public class TelegramUserInterface : IUserInterface
    {
        private const int TELEGRAM_MAX_LENGTH = 4096;

        private readonly ILogger<TelegramUserInterface> _logger;
        private readonly TelegramBotConfiguration _configuration;

        private TelegramBotClient _bot;

        private CancellationToken _cancellationToken;

        private long _chatId;

        public event EventHandler<MyEventArgs> OnGetProcessListRequest;
        public event EventHandler<MyEventArgs> OnGetScreenshotRequest;

        private Queue<object> _msgQueue = new Queue<object>();
        private object _msgQueueLock = new object();

        public TelegramUserInterface(
            IOptions<TelegramBotConfiguration> options,
            ILogger<TelegramUserInterface> logger)
        {
            _logger = logger;

            _configuration = options?.Value
                ?? throw new ArgumentNullException(nameof(options));

            _chatId = _configuration.ChatId;

            _logger.LogDebug("TelegramBot created.");
        }

        public async Task SendNotification(string message)
        {
            //if (message.Length < TELEGRAM_MAX_LENGTH)
            //    await AddMessageToQueue(message);
            //else
            //{
                // разбивка на части длинного сообщения
                for (int i = 0; i < message.Length; i += TELEGRAM_MAX_LENGTH)
                {
                    int messagePartEndIndex =
                        message.Length - i > TELEGRAM_MAX_LENGTH
                        ? TELEGRAM_MAX_LENGTH
                        : message.Length - i - 1;

                    string messagePart = message.Substring(i, messagePartEndIndex);
                    await AddMessageToQueue(messagePart);
                }
            //}
            await StartSendingMessages();
        }


        public async Task SendNotification(Bitmap screenshot, string caption)
        {
            await AddMessageToQueue(caption);
            await AddMessageToQueue(screenshot);

            await StartSendingMessages();
        }


        private Task _sendingMessagesTask;

        private async Task StartSendingMessages()
        {
            if (_sendingMessagesTask == null
                || _sendingMessagesTask.IsCompleted)
            {
                // запустить процесс отправки сообщений из очереди
                _sendingMessagesTask = SendMessages();
            }
        }

        private async Task SendMessages()
        {
            while (_msgQueue.Count > 0
                && !_cancellationToken.IsCancellationRequested)
            {
                object objectToSend = await GetMessageFromQueue();

                bool messageSent = false;

                while (!messageSent
                    && !_cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        var chatId = new ChatId(_chatId);

                        Type objectType = objectToSend.GetType();

                        if (objectType == typeof(string))
                        {
                            var msgToSend = (string)objectToSend;

                            var msg =
                                await _bot.SendMessage(
                                    chatId: chatId,
                                    text: msgToSend,
                                    cancellationToken: _cancellationToken);
                        }
                        else if (objectType == typeof(Bitmap))
                        {
                            var bitmapStream = new MemoryStream();

                            ((Bitmap)objectToSend).Save(bitmapStream, format: ImageFormat.Png);

                            bitmapStream.Position = 0;

                            InputFile photo = InputFile.FromStream(bitmapStream);

                            var msg =
                                await _bot.SendPhoto(
                                    chatId: chatId,
                                    photo: photo);
                        }
                        messageSent = true;
                    }
                    catch (ApiRequestException tex)
                    {
                        // Telegram.Bot.Exceptions.ApiRequestException: 'Too Many Requests: retry after 5'

                        string msg = tex.Message;
                        _logger.LogError(msg);

                        // аналиизируем ошибку
                        string[] msgParts = msg.Split(':');

                        string errType = msgParts[0].Trim();
                        string errMsg = "";

                        if (msgParts.Length > 1)
                        {
                            errMsg = msgParts[1].Trim();
                        }

                        if (errType == "Too Many Requests")
                        {
                            // 'Too Many Requests: retry after 5'
                            int telegramDelay = GetDelayFromErrorMessage(errMsg);

                            if (telegramDelay > 0)
                            {
                                await Task.Delay(
                                    telegramDelay,
                                    _cancellationToken);
                            }
                        }
                        else
                        {
                            messageSent = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        var msg = ex.Message;
                        _logger.LogError(msg);

                        messageSent = true;
                    }
                }
            }
        }

        private async Task<object> GetMessageFromQueue()
        {
            object objectToSend;

            lock (_msgQueueLock)
            {
                objectToSend = _msgQueue.Dequeue();
            }

            return objectToSend;
        }

        private async Task AddMessageToQueue(object objectToSend)
        {
            lock (_msgQueueLock)
            {
                _msgQueue.Enqueue(objectToSend);
            }
        }

        public static int GetDelayFromErrorMessage(string msg)
        {
            // Too Many Requests: retry after 5
            int delayMilliSec = 1000;

            if (msg.StartsWith("retry after"))
            {
                var intervalStr = msg.Replace("retry after", "").Trim();

                if (int.TryParse(intervalStr, out int delaySec))
                {
                    delayMilliSec = delaySec * 1000;
                }
            }

            return delayMilliSec;
        }

        public async Task Start(CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;

            _bot = new TelegramBotClient(_configuration.BotToken, cancellationToken: _cancellationToken);

            User me = await _bot.GetMe();
            //await _bot.DeleteWebhook();          // you may comment this line if you find it unnecessary
            //await _bot.DropPendingUpdates();     // you may comment this line if you find it unnecessary

            _bot.OnError += OnError;
            _bot.OnMessage += OnMessage;
            _bot.OnUpdate += OnUpdate;

            _logger.LogDebug($"TelegramBot started. {me.Id} {me.Username} {me.FirstName} {me.LastName}");
        }

        private async Task OnUpdate(Update update)
        {
            string mode = "upd";

            long chatId = update.Message?.Chat?.Id ?? 0;

            long userId = update.Message?.From?.Id ?? 0;

            string text = update.Message?.Text ?? "";

            var eventArgs = new MyEventArgs()
            {
                MsgType = update.Type.ToString(),
                ChatId = chatId,
                Text = text,
            };

            string msg = $"{mode} {chatId} {userId} {text}";
            _logger.LogInformation(msg);

            if (text.Equals("/processlist"))
                OnGetProcessListRequest?.Invoke(this, eventArgs);
            else if (text.Equals("/screenshot"))
                OnGetScreenshotRequest?.Invoke(this, eventArgs);
        }

        private async Task OnMessage(Message message, UpdateType type)
        {
            string mode = "new";

            long chatId = message.Chat?.Id ?? 0;

            long userId = message.From?.Id ?? 0;

            string text = message.Text ?? "";

            var eventArgs = new MyEventArgs()
            {
                MsgType = type.ToString(),
                ChatId = chatId,
                Text = text
            };

            var entities = message.Entities;
            var entityValues = message.EntityValues;

            string msg = $"{mode} {chatId} {userId} {text}";
            _logger.LogInformation(msg);

            if (text.Equals("/processlist"))
                OnGetProcessListRequest?.Invoke(this, eventArgs);
            else if (text.Equals("/screenshot"))
                OnGetScreenshotRequest?.Invoke(this, eventArgs);
        }

        private async Task OnError(Exception exception, HandleErrorSource source)
        {
            var errMsg = source.ToString();
            _logger.LogError(errMsg, exception);
        }

        public async Task Stop()
        {
        }
    }
}
