using System;
using System.IO;
using Kaos.Core;
using NUnit.Framework;
using UnityEngine;

namespace Kaos.Tests.EditMode
{
    /// <summary>Yerel hata günlüğünü denetler (F19.4): yazma, tekrar sınırı, dosya boyutu sınırı.</summary>
    public sealed class ErrorLogTests
    {
        private string _dir;
        private string _oldPath;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "kaos_errorlog_" + Guid.NewGuid().ToString("N"));
            _oldPath = ErrorLog.FilePath;
            ErrorLog.FilePath = Path.Combine(_dir, "errors.txt");
            ErrorLog.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            ErrorLog.FilePath = _oldPath;
            ErrorLog.ResetForTests();
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, recursive: true);
            }
        }

        [Test]
        public void Write_AppendsEntryWithVersionAndStack()
        {
            Assert.That(ErrorLog.Write(LogType.Exception, "Boom", "at Foo()", new DateTime(2026, 12, 1, 10, 0, 0)), Is.True);
            string text = File.ReadAllText(ErrorLog.FilePath);
            Assert.That(text, Does.Contain("2026-12-01 10:00:00"));
            Assert.That(text, Does.Contain("Boom"));
            Assert.That(text, Does.Contain("at Foo()"));
            Assert.That(text, Does.Contain("v" + Application.version));
        }

        [Test]
        public void Write_SameErrorOnlyAFewTimes()
        {
            int written = 0;
            for (int i = 0; i < 10; i++)
            {
                if (ErrorLog.Write(LogType.Error, "Aynı hata", null, DateTime.Now))
                {
                    written++;
                }
            }

            Assert.That(written, Is.EqualTo(ErrorLog.MaxRepeats));
            Assert.That(ErrorLog.Write(LogType.Error, "Başka hata", null, DateTime.Now), Is.True);
        }

        [Test]
        public void Write_RotatesWhenFileTooBig()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(ErrorLog.FilePath, new string('x', (int)ErrorLog.MaxBytes + 10));
            Assert.That(ErrorLog.Write(LogType.Error, "Yeni", null, DateTime.Now), Is.True);
            Assert.That(File.Exists(ErrorLog.FilePath + ".old"), Is.True);
            Assert.That(new FileInfo(ErrorLog.FilePath).Length, Is.LessThan(1000));
        }
    }
}
