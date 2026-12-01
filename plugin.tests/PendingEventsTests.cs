using System.Collections.Generic;
using HomuraHimeAP.Core;
using Xunit;

namespace HomuraHimeAP.Tests;

public class PendingEventsTests
{
    private sealed class Step
    {
        internal bool Listening, Gone;
        internal readonly List<string> Heard = new();
    }

    private static int Deliver(PendingEvents<Step> pending) =>
        pending.Deliver(step => !step.Gone, (step, _) => step.Listening, (step, name) => step.Heard.Add(name));

    [Fact]
    public void AnEventIsKeptUntilItsStepListensAndThenSentOnce()
    {
        var step = new Step();
        var pending = new PendingEvents<Step>();
        pending.Keep(step, "OnSubmit");

        Assert.Equal(0, Deliver(pending)); // the quest has not got there yet
        Assert.Empty(step.Heard);

        step.Listening = true;
        Assert.Equal(1, Deliver(pending));
        Assert.Equal(new[] { "OnSubmit" }, step.Heard);

        Assert.Equal(0, Deliver(pending)); // it is not sent a second time
        Assert.Single(step.Heard);
    }

    [Fact]
    public void TheSameEventKeptTwiceIsSentOnce()
    {
        var step = new Step { Listening = true };
        var pending = new PendingEvents<Step>();
        pending.Keep(step, "OnSubmit");
        pending.Keep(step, "OnSubmit");

        Deliver(pending);

        Assert.Single(step.Heard);
    }

    [Fact]
    public void AnEventOfAStepThatIsGoneIsForgotten()
    {
        var step = new Step { Gone = true, Listening = true };
        var pending = new PendingEvents<Step>();
        pending.Keep(step, "OnSubmit");

        Assert.Equal(0, Deliver(pending));
        Assert.Equal(0, pending.Count);
        Assert.Empty(step.Heard);
    }

    [Fact]
    public void DifferentEventsAndStepsAreKeptApart()
    {
        var first = new Step { Listening = true };
        var second = new Step();
        var pending = new PendingEvents<Step>();
        pending.Keep(first, "OnSubmit");
        pending.Keep(first, "OnOther");
        pending.Keep(second, "OnSubmit");

        Assert.Equal(2, Deliver(pending));
        Assert.Equal(1, pending.Count); // the second step still waits
    }

    [Theory]
    [InlineData("OnNecessaryItems", true, "Nothing")]      // the game's own call reaches a step that listens
    [InlineData("OnNecessaryItems", false, "Keep")]        // an early hand-in: the call would be lost
    [InlineData("OnAlreadyGave", true, "DeliverNow")]      // a world stuck by it: the quest is told again
    [InlineData("OnAlreadyGave", false, "Keep")]           // told when it starts to listen
    [InlineData("OnTakeItem", false, "Nothing")]           // the NPC's other events are not ours
    [InlineData("OnUnnecessaryItems", true, "Nothing")]
    public void TheNpcEventsAreDealtWithByWhetherTheQuestListens(string npcEvent, bool listens, string expected) =>
        Assert.Equal(expected, HandInRules.Decide(npcEvent, listens).ToString());
}
