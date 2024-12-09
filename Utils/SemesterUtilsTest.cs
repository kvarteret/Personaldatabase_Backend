using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KvarteretBackend.Utils;

[TestClass]
public class SemesterUtilsTest
{
    [TestMethod]
    [DataRow(20251, 2025, 01, 01)]
    [DataRow(20251, 2025, 06, 30)]
    [DataRow(20252, 2025, 07, 10)]
    [DataRow(20242, 2024, 12, 6)]
    [DataRow(20242, 2024, 10, 5)]
    [DataRow(20132, 2013, 10, 5)]
    public void GetCurrentSemester_Ok(int expectedSemester, int year, int month, int day)
    {
        var december = new DateTime(year, month, day);
        var result = SemesterUtils.GetCurrentSemester(december);
        Assert.AreEqual(expectedSemester, result);
    }
    
    [TestMethod]
    [DataRow(20251, "2025 Vår")]
    [DataRow(20252, "2025 Høst")]
    [DataRow(20242, "2024 Høst")]
    [DataRow(20132, "2013 Høst")]
    public void GetSemesterString_Ok(int semester, string expected)
    {
        var result = SemesterUtils.GetSemesterString(semester);
        Assert.AreEqual(expected, result);
    }
}