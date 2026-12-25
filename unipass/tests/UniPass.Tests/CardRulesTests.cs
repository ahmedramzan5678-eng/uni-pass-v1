using System.ComponentModel.DataAnnotations;
using System.Text;
using UniPass.Api.Application;
using UniPass.Api.Contracts;
using UniPass.Api.Middleware;
using Xunit;

namespace UniPass.Tests;

public sealed class CardRulesTests
{
    [Theory]
    [InlineData("DEMO-0001", true)]
    [InlineData("DEMO-AB0001234567890123456789", true)]
    [InlineData("DEMO-000", false)]
    [InlineData("DEMO-1234567890123456789012345", false)]
    [InlineData("1234567890", false)]
    [InlineData("DEMO-1234\n", false)]
    [InlineData("demo-0001", false)]
    [InlineData("DEMO-١٢٣٤", false)]
    [InlineData(" DEMO-0001", false)]
    public void SimulatorRejectsAmbiguousCodesAndPreservesLeadingZeros(string code, bool valid)
    {
        foreach (CardInput input in new CardInput[] { new IssueCard { Code = code, StudentId = 1 },
                    new ScanRequest { Code = code, SessionId = 1 } })
            Assert.Equal(valid, Validator.TryValidateObject(input, new ValidationContext(input), null, true));
        if (valid) Assert.Equal(code, Encoding.ASCII.GetString(CardService.Identifier(code)));
        else Assert.Equal(400, Assert.Throws<ApiException>(() => CardService.Identifier(code)).Status);
    }

    [Theory]
    [InlineData("Active", "Suspended", "Suspended", false)]
    [InlineData("Suspended", "Active", "Active", false)]
    [InlineData("Active", "Inactive", "Inactive", false)]
    [InlineData("Inactive", "Released", "Inactive", true)]
    [InlineData("Active", "Released", "Inactive", true)]
    [InlineData("Suspended", "Lost", "Lost", true)]
    [InlineData("Active", "Replaced", "Replaced", true)]
    [InlineData("Active", "Revoked", "Retired", true)]
    public void ChangesPreserveOrEndTheCurrentAssignment(string from, string to, string stored, bool ended)
        => Assert.Equal((stored, ended), CardService.Transition(from, to));

    [Theory]
    [InlineData("Lost", "Active", 409)]
    [InlineData("Replaced", "Active", 409)]
    [InlineData("Retired", "Active", 409)]
    [InlineData("Suspended", "Suspended", 409)]
    [InlineData("Active", "Unknown", 400)]
    public void FinalStatesAndInvalidCommandsAreRejected(string from, string to, int status)
        => Assert.Equal(status, Assert.Throws<ApiException>(() => CardService.Transition(from, to)).Status);
}
