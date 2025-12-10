using Grpc.Core;
using ProiectMPA.Grpc; 

namespace ProiectMPA.Grpc.Services
{
    public class TicketService : TicketSystem.TicketSystemBase
    {
        private readonly ILogger<TicketService> _logger;

        public TicketService(ILogger<TicketService> logger)
        {
            _logger = logger;
        }

        public override Task<TicketReply> GetTicketStatus(TicketRequest request, ServerCallContext context)
        {

            bool isSoldOut = request.MovieTitle.ToLower().Contains("soldout");

            bool available = !isSoldOut;
            int tickets = available ? new Random().Next(5, 50) : 0;
            string msg = available ? "Locuri disponibile!" : "Locuri indisponibile";

            return Task.FromResult(new TicketReply
            {
                IsAvailable = available,
                RemainingTickets = tickets,
                Message = msg
            });
        }
    }
}