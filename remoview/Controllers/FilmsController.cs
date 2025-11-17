using Microsoft.AspNetCore.Mvc;
using remoview.Data;
using remoview.Dtos;
using remoview.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization; // [Authorize] için eklendi
using System.Security.Claims; // Kullanıcı ID'sini token'dan almak için eklendi

namespace remoview.Controllers
{
    [Route("api/[controller]")] // Bu controller'a api/films adresinden erişilecek
    [ApiController]
    public class FilmsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public FilmsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --- YARDIMCI METOT ---
        // Token'dan o an giriş yapmış kullanıcının ID'sini alır
        private int GetUserIdFromToken()
        {
            // ClaimTypes.NameIdentifier, bizim AuthController'da token'ı oluştururken "Sub" (Subject) olarak kaydettiğimiz User.Id'dir.
            var userIdClaim = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);

            if (userIdClaim == null)
            {
                // Bu durumun [Authorize] olan bir yerde olmaması gerekir ama güvenlik için ekleyelim.
                throw new Exception("Kullanıcı kimliği token içinde bulunamadı.");
            }

            return int.Parse(userIdClaim.Value);
        }
        // ---------------------


        // GET: api/films
        // Tüm filmleri listeler (Herkes erişebilir)
        [HttpGet]
        public async Task<IActionResult> GetAllFilms()
        {
            var films = await _context.Films
                .Select(f => new FilmSummaryDto // DTO'muz zaten günceldi
                {
                    Id = f.Id,
                    Title = f.Title,
                    PosterUrl = f.PosterUrl,
                    AverageRating = f.Ratings.Any() ? f.Ratings.Average(r => r.Value) : 0,

                    // ESKİSİ: Genre = f.Genre,
                    // YENİSİ: İlişkili Genres tablosuna git, Name'lerini seç ve Listeye çevir
                    Genres = f.Genres.Select(g => g.Name).ToList()
                })
                .ToListAsync();

            return Ok(films);
        }

        // GET: api/films/5
        // Tek bir filmin detayını getirir (Herkes erişebilir)
        [HttpGet("{id}")]
        public async Task<IActionResult> GetFilmById(int id)
        {
            var film = await _context.Films
                .Include(f => f.Reviews)
                .Include(f => f.Ratings)
                .Include(f => f.Genres) // <-- Türleri de veritabanından çekmek için EKLENDİ
                .Where(f => f.Id == id)
                .Select(f => new FilmDetailDto
                {
                    Id = f.Id,
                    Title = f.Title,
                    PosterUrl = f.PosterUrl,
                    AverageRating = f.Ratings.Any() ? f.Ratings.Average(r => r.Value) : 0,
                    Reviews = f.Reviews.Select(r => new ReviewDto
                    {
                        Id = r.Id,
                        Comment = r.Comment,
                        CreatedAt = r.CreatedAt,
                        UserId = r.UserId
                    }).ToList(),

                    // ESKİSİ: Genre = f.Genre,
                    // YENİSİ: İlişkili Genres tablosuna git, Name'lerini seç ve Listeye çevir
                    Genres = f.Genres.Select(g => g.Name).ToList()
                })
                .FirstOrDefaultAsync();

            if (film == null)
            {
                return NotFound(); // Film bulunamadı
            }

            return Ok(film); // Artık FilmDetailDto döndürür
        }

        // POST: api/films
        // YENİ FİLM EKLER (Giriş yapmak ZORUNLU)
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateFilm(FilmCreateDto filmDto)
        {
            var film = new Film
            {
                Title = filmDto.Title,
                PosterUrl = filmDto.PosterUrl
                // Eski 'Genre' ataması kaldırıldı
            };

            // YENİ KISIM: Gelen ID listesindeki Türleri veritabanından bul
            if (filmDto.GenreIds != null && filmDto.GenreIds.Any())
            {
                // ID'leri filmDto.GenreIds listesinde olan Türleri veritabanından bul
                var genresFromDb = await _context.Genres
                    .Where(g => filmDto.GenreIds.Contains(g.Id))
                    .ToListAsync();

                // Bulunan Türleri, yeni oluşturduğumuz filmin 'Genres' koleksiyonuna ekle
                film.Genres = genresFromDb;
            }

            _context.Films.Add(film);
            await _context.SaveChangesAsync();

            // ... (await _context.SaveChangesAsync(); satırından sonra) ...

            // DEĞİŞİKLİK BURADA: Artık FilmCreateResponseDto kullan
            var createdFilmDto = new FilmCreateResponseDto
            {
                Id = film.Id,
                Title = film.Title,
                PosterUrl = film.PosterUrl,
                Genres = film.Genres.Select(g => g.Name).ToList() // Metin listesi
            };

            return CreatedAtAction(nameof(GetFilmById), new { id = film.Id }, createdFilmDto);
        }

        // POST: api/films/5/ratings
        // BİR FİLME PUAN VERİR (Giriş yapmak ZORUNLU)
        [HttpPost("{filmId}/ratings")]
        [Authorize] // <-- Giriş yapmak zorunlu
        public async Task<IActionResult> AddRating(int filmId, RatingCreateDto ratingDto)
        {
            var userId = GetUserIdFromToken(); // Token'dan giriş yapan kullanıcının ID'sini al

            // 1. Film var mı?
            var filmExists = await _context.Films.AnyAsync(f => f.Id == filmId);
            if (!filmExists)
            {
                return NotFound("Film bulunamadı.");
            }

            // 2. Bu kullanıcı bu filme daha önce puan vermiş mi?
            var existingRating = await _context.Ratings
                .FirstOrDefaultAsync(r => r.FilmId == filmId && r.UserId == userId);

            if (existingRating != null)
            {
                // Daha önce puan vermiş, puanını GÜNCELLE
                existingRating.Value = ratingDto.Value;
                _context.Ratings.Update(existingRating);
            }
            else
            {
                // İlk defa puan veriyor, YENİ oluştur
                var rating = new Rating
                {
                    Value = ratingDto.Value,
                    FilmId = filmId,
                    UserId = userId
                };
                _context.Ratings.Add(rating);
            }

            await _context.SaveChangesAsync();
            return Ok(new { Message = "Puan başarıyla eklendi/güncellendi." });
        }

        // POST: api/films/5/reviews
        // BİR FİLME YORUM YAPAR (Giriş yapmak ZORUNLU)
        [HttpPost("{filmId}/reviews")]
        [Authorize] // <-- Giriş yapmak zorunlu
        public async Task<IActionResult> AddReview(int filmId, ReviewCreateDto reviewDto)
        {
            var userId = GetUserIdFromToken(); // Token'dan giriş yapan kullanıcının ID'sini al

            // Film var mı?
            var filmExists = await _context.Films.AnyAsync(f => f.Id == filmId);
            if (!filmExists)
            {
                return NotFound("Film bulunamadı.");
            }

            var review = new Review
            {
                Comment = reviewDto.Comment,
                FilmId = filmId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Yorum başarıyla eklendi." });
        }
        // YENİ METOT 1: DÜZENLEMEK İÇİN FİLM VERİSİ GETİRİR
        // GET: api/films/5/edit
        [HttpGet("{id}/edit")]
        [Authorize] // Sadece giriş yapanlar düzenleme verisi çekebilsin
        public async Task<ActionResult<FilmEditDto>> GetFilmForEdit(int id)
        {
            var film = await _context.Films
                .Include(f => f.Genres) // İlişkili Türleri yükle
                .Where(f => f.Id == id)
                .Select(f => new FilmEditDto // Yeni DTO'muzu kullan
                {
                    Title = f.Title,
                    PosterUrl = f.PosterUrl,
                    // Filmin şu an sahip olduğu Türlerin ID'lerini bir liste yap
                    SelectedGenreIds = f.Genres.Select(g => g.Id).ToList()
                })
                .FirstOrDefaultAsync();

            if (film == null)
            {
                return NotFound();
            }

            return Ok(film);
        }

        // YENİ METOT 2: FİLMİ GÜNCELLER
        // PUT: api/films/5
        [HttpPut("{id}")]
        [Authorize] // Sadece giriş yapanlar güncelleyebilsin
        public async Task<IActionResult> UpdateFilm(int id, FilmUpdateDto filmDto)
        {
            var filmToUpdate = await _context.Films
                .Include(f => f.Genres) // Filmin mevcut Türlerini de yükle
                .FirstOrDefaultAsync(f => f.Id == id);

            if (filmToUpdate == null)
            {
                return NotFound();
            }

            // 1. Basit alanları güncelle
            filmToUpdate.Title = filmDto.Title;
            filmToUpdate.PosterUrl = filmDto.PosterUrl;

            // 2. Türleri (Genre) güncelle

            // Önce filmin mevcut tüm Türlerini TEMİZLE
            filmToUpdate.Genres.Clear();

            // Sonra DTO'dan gelen yeni Tür ID'lerini bul ve ekle
            if (filmDto.GenreIds != null && filmDto.GenreIds.Any())
            {
                var newGenres = await _context.Genres
                    .Where(g => filmDto.GenreIds.Contains(g.Id))
                    .ToListAsync();

                filmToUpdate.Genres = newGenres;
            }

            // 3. Veritabanına kaydet
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Film başarıyla güncellendi." });
        }

    }
}