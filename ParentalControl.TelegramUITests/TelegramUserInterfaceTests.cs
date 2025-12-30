using Microsoft.VisualStudio.TestTools.UnitTesting;
using ParentalControl.TelegramUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParentalControl.TelegramUI.Tests
{
    [TestClass()]
    public class TelegramUserInterfaceTests
    {
        [TestMethod()]
        [DataRow("retry after 3", 3000)]
        [DataRow("retry after 5", 5000)]
        [DataRow("retry after 30", 30000)]
        public void GetDelayFromErrorMessageTest(string srcStr, int expectedDelay)
        {
            var actualDelay = TelegramUserInterface.GetDelayFromErrorMessage(srcStr);
            
            Assert.AreEqual(expectedDelay, actualDelay);
        }
    }
}