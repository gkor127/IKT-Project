using EszkozFoglalo.Api.Controllers;
using EszkozFoglalo.Api.Models;

namespace EszkozFoglalo.Tests;

public class TicketStatusTests
{
    [Theory]
    [InlineData(TicketStatus.New, TicketStatus.InProgress, true)]
    [InlineData(TicketStatus.New, TicketStatus.Rejected, true)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Resolved, true)]
    [InlineData(TicketStatus.New, TicketStatus.Resolved, false)]
    [InlineData(TicketStatus.Resolved, TicketStatus.New, false)]
    [InlineData(TicketStatus.Rejected, TicketStatus.InProgress, false)]
    public void Statuszvaltas_szabalyai(TicketStatus from, TicketStatus to, bool expected)
    {
        Assert.Equal(expected, TicketsController.IsValidTransition(from, to));
    }
}
