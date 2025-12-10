using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProiectMPA.Data;
using ProiectMPA.Models;
using System.Net.Http;
using System.Net.Http.Json;
using ProiectMPA.Grpc; // Namespace-ul pentru gRPC

namespace ProiectMPA.Controllers
{
    public class MoviesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly TicketSystem.TicketSystemClient _grpcClient; // Clientul gRPC

        // Constructor modificat sa primeasca si gRPC
        public MoviesController(AppDbContext context, TicketSystem.TicketSystemClient grpcClient)
        {
            _context = context;
            _grpcClient = grpcClient;
        }

        // GET: Movies
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.Movies.Include(m => m.Director).Include(m => m.Genre);
            return View(await appDbContext.ToListAsync());
        }

        // GET: Movies/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var movie = await _context.Movies
                .Include(m => m.Director)
                .Include(m => m.Genre)
                .Include(m => m.MovieCasts).ThenInclude(mc => mc.Actor)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null) return NotFound();

            // --- COD gRPC: Verificam biletele ---
            try
            {
                // Cream cererea cu titlul filmului
                var ticketRequest = new TicketRequest { MovieTitle = movie.Title };

                // Trimitem cererea la server
                var ticketReply = await _grpcClient.GetTicketStatusAsync(ticketRequest);

                // Salvam raspunsul ca sa il afisam in pagina
                ViewBag.TicketMessage = ticketReply.Message;
                ViewBag.TicketCount = ticketReply.RemainingTickets;
                ViewBag.IsAvailable = ticketReply.IsAvailable;
            }
            catch
            {
                ViewBag.TicketMessage = "Serverul de bilete nu raspunde (Verifica daca proiectul gRPC ruleaza).";
                ViewBag.IsAvailable = false;
            }
            // ------------------------------------

            return View(movie);
        }

        // GET: Movies/Create
        public IActionResult Create()
        {
            ViewData["DirectorId"] = new SelectList(_context.Directors, "Id", "FullName");
            ViewData["GenreId"] = new SelectList(_context.Genres, "Id", "Name");
            return View();
        }

        // POST: Movies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,ReleaseDate,Price")] Movie movie,
            string genreName, string directorFirstName, string directorLastName, string actorsString)
        {
            // 1. GEN (Find or Create)
            var existingGenre = await _context.Genres.FirstOrDefaultAsync(g => g.Name == genreName);
            if (existingGenre != null) movie.GenreId = existingGenre.Id;
            else
            {
                var newGenre = new Genre { Name = genreName };
                _context.Add(newGenre);
                await _context.SaveChangesAsync();
                movie.GenreId = newGenre.Id;
            }

            // 2. REGIZOR (Find or Create)
            var existingDirector = await _context.Directors.FirstOrDefaultAsync(d => d.FirstName == directorFirstName && d.LastName == directorLastName);
            if (existingDirector != null) movie.DirectorId = existingDirector.Id;
            else
            {
                var newDirector = new Director { FirstName = directorFirstName, LastName = directorLastName };
                _context.Add(newDirector);
                await _context.SaveChangesAsync();
                movie.DirectorId = newDirector.Id;
            }

            ModelState.Remove("Genre");
            ModelState.Remove("Director");

            if (ModelState.IsValid)
            {
                _context.Add(movie);
                await _context.SaveChangesAsync();

                // 3. ACTORI
                if (!string.IsNullOrEmpty(actorsString))
                {
                    var actorNames = actorsString.Split(',');
                    foreach (var name in actorNames)
                    {
                        var fullName = name.Trim();
                        var namesParts = fullName.Split(' ');
                        if (namesParts.Length >= 2)
                        {
                            string fName = namesParts[0];
                            string lName = namesParts[namesParts.Length - 1];
                            var actor = await _context.Actors.FirstOrDefaultAsync(a => a.FirstName == fName && a.LastName == lName);

                            if (actor == null)
                            {
                                actor = new Actor { FirstName = fName, LastName = lName };
                                _context.Add(actor);
                                await _context.SaveChangesAsync();
                            }
                            _context.Add(new MovieCast { MovieId = movie.Id, ActorId = actor.Id });
                        }
                    }
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction(nameof(Index));
            }
            return View(movie);
        }

        // --- AI Sentiment Analysis ---
        public IActionResult AnalyzeReview() => View();

        [HttpPost]
        public async Task<IActionResult> AnalyzeReview(string comment)
        {
            string result = "";
            using (var client = new HttpClient())
            {
                string apiUrl = "http://localhost:5045/api/Sentiment";
                try
                {
                    var response = await client.PostAsJsonAsync(apiUrl, comment);
                    if (response.IsSuccessStatusCode) result = await response.Content.ReadAsStringAsync();
                    else result = "Error: Robotul nu raspunde.";
                }
                catch { result = "Error: API-ul nu este pornit."; }
            }
            ViewBag.Prediction = result;
            ViewBag.LastComment = comment;
            return View();
        }

        // Edit, Delete etc.
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var movie = await _context.Movies.FindAsync(id);
            if (movie == null) return NotFound();
            ViewData["DirectorId"] = new SelectList(_context.Directors, "Id", "FullName", movie.DirectorId);
            ViewData["GenreId"] = new SelectList(_context.Genres, "Id", "Name", movie.GenreId);
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,ReleaseDate,Price,GenreId,DirectorId")] Movie movie)
        {
            if (id != movie.Id) return NotFound();
            ModelState.Remove("Genre"); ModelState.Remove("Director");
            if (ModelState.IsValid)
            {
                _context.Update(movie);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(movie);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var movie = await _context.Movies.Include(m => m.Director).Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null) return NotFound();
            return View(movie);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie != null) _context.Movies.Remove(movie);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MovieExists(int id) => _context.Movies.Any(e => e.Id == id);
    }
}