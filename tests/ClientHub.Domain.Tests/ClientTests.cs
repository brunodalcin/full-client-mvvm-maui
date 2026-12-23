using ClientHub.Domain;

namespace ClientHub.Domain.Tests;

public class ClientTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 15);
    private static readonly Guid Agent = Guid.NewGuid();

    private static Client NewClient(ClientStatus status = ClientStatus.Lead)
    {
        var details = ClientDetails.TryCreate(
            "Maria", "Silva", "maria@example.com", null, new DateOnly(1990, 1, 31), "Rua A, 10", Today, out _);
        var client = new Client(details!, Now);
        if (status != ClientStatus.Lead)
            client.ChangeStatus(ClientStatus.Active);
        if (status == ClientStatus.Inactive)
            client.ChangeStatus(ClientStatus.Inactive);
        return client;
    }

    private static void AssertRule(string code, Action action) =>
        Assert.Equal(code, Assert.Throws<DomainRuleException>(action).Code);

    [Fact]
    public void Starts_as_a_lead() => Assert.Equal(ClientStatus.Lead, NewClient().Status);

    [Theory]
    [InlineData(ClientStatus.Lead, ClientStatus.Active, true)]
    [InlineData(ClientStatus.Active, ClientStatus.Inactive, true)]
    [InlineData(ClientStatus.Inactive, ClientStatus.Active, true)]
    [InlineData(ClientStatus.Lead, ClientStatus.Inactive, false)]
    [InlineData(ClientStatus.Active, ClientStatus.Lead, false)]
    [InlineData(ClientStatus.Inactive, ClientStatus.Lead, false)]
    [InlineData(ClientStatus.Active, ClientStatus.Active, false)]
    public void Only_allowed_status_changes_go_through(ClientStatus from, ClientStatus to, bool allowed)
    {
        var client = NewClient(from);

        if (allowed)
        {
            client.ChangeStatus(to);
            Assert.Equal(to, client.Status);
        }
        else
        {
            AssertRule("invalid_status_change", () => client.ChangeStatus(to));
            Assert.Equal(from, client.Status);
        }
    }

    [Fact]
    public void Deactivating_cancels_pending_follow_ups_and_keeps_completed_ones()
    {
        var client = NewClient(ClientStatus.Active);
        var done = client.ScheduleFollowUp("Send proposal", Today, Agent, Today);
        var pending = client.ScheduleFollowUp("Call back", Today.AddDays(3), Agent, Today);
        done.Complete(Now);

        client.ChangeStatus(ClientStatus.Inactive);

        Assert.Equal(FollowUpStatus.Completed, done.Status);
        Assert.Equal(FollowUpStatus.Cancelled, pending.Status);
    }

    [Fact]
    public void Inactive_clients_get_no_new_follow_ups() =>
        AssertRule("client_inactive", () => NewClient(ClientStatus.Inactive).ScheduleFollowUp("Call", Today, Agent, Today));

    [Fact]
    public void Follow_ups_cannot_be_due_in_the_past() =>
        AssertRule("due_date_in_past", () => NewClient().ScheduleFollowUp("Call", Today.AddDays(-1), Agent, Today));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Interactions_and_follow_ups_need_text(string? text)
    {
        var client = NewClient();

        Assert.Throws<DomainValidationException>(() => client.LogInteraction(InteractionType.Note, text, Agent, Now));
        Assert.Throws<DomainValidationException>(() => client.ScheduleFollowUp(text, Today, Agent, Today));
        Assert.Empty(client.Interactions);
        Assert.Empty(client.FollowUps);
    }

    [Fact]
    public void A_follow_up_becomes_overdue_the_day_after_it_was_due()
    {
        var followUp = NewClient().ScheduleFollowUp("Call", Today, Agent, Today);

        Assert.False(followUp.IsOverdue(Today));
        Assert.True(followUp.IsOverdue(Today.AddDays(1)));

        followUp.Complete(Now);
        Assert.False(followUp.IsOverdue(Today.AddDays(1)));
    }

    [Fact]
    public void A_follow_up_is_completed_only_once()
    {
        var followUp = NewClient().ScheduleFollowUp("Call", Today, Agent, Today);
        followUp.Complete(Now);

        AssertRule("follow_up_closed", () => followUp.Complete(Now));
    }

    [Fact]
    public void Archiving_cancels_pending_follow_ups_and_freezes_the_client()
    {
        var client = NewClient();
        var followUp = client.ScheduleFollowUp("Call", Today, Agent, Today);

        client.Archive(Now);

        Assert.Equal(FollowUpStatus.Cancelled, followUp.Status);
        AssertRule("client_archived", () => client.Archive(Now));
        AssertRule("client_archived", () => client.ChangeStatus(ClientStatus.Active));
        AssertRule("client_archived", () => client.LogInteraction(InteractionType.Note, "Hi", Agent, Now));
    }
}
