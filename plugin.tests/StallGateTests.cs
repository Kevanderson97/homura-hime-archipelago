using HomuraHimeAP.Patches;
using Xunit;

namespace HomuraHimeAP.Tests;

public class StallGateTests
{
    private const string Buy = "Level4_C1A4_Dialogue_Booth003_Outro_Selection01";

    [Theory]
    [InlineData(true, Buy, false, LineAction.Replace)]                              // the first line after "buy" says why
    [InlineData(true, Buy, true, LineAction.Cut)]                                   // the rest of the branch is dropped
    [InlineData(false, Buy, false, LineAction.Keep)]                                // not refusing: the stall's own line
    [InlineData(true, "Level4_C1A4_Dialogue_Booth003_Outro", false, LineAction.Keep)] // the lines before the choice are untouched
    [InlineData(true, "Level4_C1A3_NurikabeMission", false, LineAction.Keep)]       // any other dialog is untouched
    [InlineData(true, null, false, LineAction.Keep)]
    public void TheRefusalReplacesTheLinesAfterBuy(bool refusing, string label, bool said, LineAction expected)
    {
        Assert.Equal(expected, StallGate.Decide(refusing, label, said));
    }
}
