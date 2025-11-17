using remoview.Dtos;
using remoview.Models; // Film ve Genre modeli için
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Collections.Generic; // List<T> için eklendi

namespace Remoview.Web.Services
{
    public class ApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly LocalStorageService _localStorageService;

        public ApiClient(IHttpClientFactory httpClientFactory, LocalStorageService localStorageService)
        {
            _httpClient = httpClientFactory.CreateClient("RemoviewApi");
            _localStorageService = localStorageService;
        }

        // --- GÜVENLİK (AUTH) METOTLARI ---

        private async Task EnsureAuthHeaderAsync()
        {
            if (_httpClient.DefaultRequestHeaders.Authorization != null) return;
            var token = await _localStorageService.GetItemAsync("authToken");
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<string> RegisterAsync(RegisterDto registerDto)
        {
            var response = await _httpClient.PostAsJsonAsync("/api/auth/register", registerDto);
            if (response.IsSuccessStatusCode)
            {
                var successResult = await response.Content.ReadFromJsonAsync<ApiMessageResponse>();
                return successResult?.Message ?? "Kayıt başarılı!";
            }
            var errorContent = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrEmpty(errorContent) && errorContent.Contains("Bu email adresi zaten kullanılıyor"))
            {
                return "Hata: Bu email adresi zaten kullanılıyor.";
            }
            return $"Hata: {errorContent}";
        }

        public async Task<string> LoginAsync(RegisterDto loginDto)
        {
            var response = await _httpClient.PostAsJsonAsync("/api/auth/login", loginDto);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                if (!string.IsNullOrEmpty(result?.Token))
                {
                    await _localStorageService.SetItemAsync("authToken", result.Token);
                    _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
                    return result.Token;
                }
            }
            return null;
        }

        public async Task LogoutAsync()
        {
            await _localStorageService.RemoveItemAsync("authToken");
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        // --- FİLM VE TÜR METOTLARI ---

        public async Task<List<Genre>> GetGenresAsync()
        {
            var response = await _httpClient.GetAsync("/api/genres");
            if (response.IsSuccessStatusCode)
            {
                var genres = await response.Content.ReadFromJsonAsync<List<Genre>>();
                return genres ?? new List<Genre>();
            }
            return new List<Genre>();
        }

        public async Task<List<FilmSummaryDto>> GetFilmsAsync()
        {
            var response = await _httpClient.GetAsync("/api/films");
            if (response.IsSuccessStatusCode)
            {
                var films = await response.Content.ReadFromJsonAsync<List<FilmSummaryDto>>();
                return films ?? new List<FilmSummaryDto>();
            }
            return new List<FilmSummaryDto>();
        }

        public async Task<FilmDetailDto?> GetFilmDetailAsync(int filmId)
        {
            var response = await _httpClient.GetAsync($"/api/films/{filmId}");
            if (response.IsSuccessStatusCode)
            {
                var filmDetail = await response.Content.ReadFromJsonAsync<FilmDetailDto>();
                return filmDetail;
            }
            return null;
        }

        public async Task<FilmCreateResponseDto?> CreateFilmAsync(FilmCreateDto filmDto)
        {
            await EnsureAuthHeaderAsync();
            var response = await _httpClient.PostAsJsonAsync("/api/films", filmDto);

            if (response.IsSuccessStatusCode)
            {
                var newFilm = await response.Content.ReadFromJsonAsync<FilmCreateResponseDto>();
                return newFilm;
            }
            return null;
        }

        // Puan ve Yorum metotları
        public async Task<bool> AddRatingAsync(int filmId, RatingCreateDto ratingDto)
        {
            await EnsureAuthHeaderAsync();
            var response = await _httpClient.PostAsJsonAsync($"/api/films/{filmId}/ratings", ratingDto);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> AddReviewAsync(int filmId, ReviewCreateDto reviewDto)
        {
            await EnsureAuthHeaderAsync();
            var response = await _httpClient.PostAsJsonAsync($"/api/films/{filmId}/reviews", reviewDto);
            return response.IsSuccessStatusCode;
        }

        // ****** YENİ EKLENEN METOTLAR BURADA (Bebek Adımı 30.A) ******

        // YENİ METOT 1: DÜZENLEMEK İÇİN FİLM VERİSİ GETİRİR (KORUMALI)
        public async Task<FilmEditDto?> GetFilmForEditAsync(int filmId)
        {
            await EnsureAuthHeaderAsync(); // Token'ı kontrol et
            var response = await _httpClient.GetAsync($"/api/films/{filmId}/edit");
            if (response.IsSuccessStatusCode)
            {
                var filmData = await response.Content.ReadFromJsonAsync<FilmEditDto>();
                return filmData;
            }
            return null; // Film bulunamazsa
        }

        // YENİ METOT 2: FİLMİ GÜNCELLER (KORUMALI)
        public async Task<bool> UpdateFilmAsync(int filmId, FilmUpdateDto filmDto)
        {
            await EnsureAuthHeaderAsync(); // Token'ı kontrol et
            // API'miz [HttpPut] kullandığı için .PutAsJsonAsync kullanıyoruz
            var response = await _httpClient.PutAsJsonAsync($"/api/films/{filmId}", filmDto);
            return response.IsSuccessStatusCode;
        }

        // ****** YENİ METOTLARIN SONU ******

        // --- Yardımcı Sınıflar ---
        private class ApiMessageResponse
        {
            public string Message { get; set; }
        }
    }

    public class LoginResponse { public string Token { get; set; } }
}