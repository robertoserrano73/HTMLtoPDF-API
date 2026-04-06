using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace HTMLtoPDF.API.Services
{
    public class ApiKeyValidator : IApiKeyValidator
    {
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ApiKeyValidator> _logger;
        private const string CACHE_KEY_PREFIX = "ApiKeyValidation_";
        private const string API_KEY_CONFIG = "ApiSettings:ApiKey";

        public ApiKeyValidator(
            IConfiguration configuration,
            IMemoryCache cache,
            ILogger<ApiKeyValidator> logger)
        {
            _configuration = configuration;
            _cache = cache;
            _logger = logger;
        }

        public bool ValidateApiKey(string apiKey)
        {
            return ValidateApiKey(apiKey, null);
        }

        public bool ValidateApiKey(string apiKey, string requiredPermission)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    _logger.LogWarning("Intento de validación con API Key vacía");
                    return false;
                }

                // Verificar si está en cache
                var cacheKey = $"{CACHE_KEY_PREFIX}{apiKey}_{requiredPermission}";
                if (_cache.TryGetValue(cacheKey, out bool cachedResult))
                {
                    _logger.LogDebug($"Validación desde cache para API Key");
                    return cachedResult;
                }

                // Obtener API Key configurada
                var configuredApiKey = _configuration.GetValue<string>(API_KEY_CONFIG);

                if (string.IsNullOrEmpty(configuredApiKey))
                {
                    _logger.LogError("API Key no configurada en appsettings.json");
                    return false;
                }

                // Validar que coincidan
                bool isValid = configuredApiKey.Equals(apiKey, StringComparison.Ordinal);

                if (isValid)
                {
                    // Cachear resultado positivo por 30 minutos
                    _cache.Set(cacheKey, true, TimeSpan.FromMinutes(30));
                    _logger.LogInformation($"API Key válida: {MaskApiKey(apiKey)}");
                }
                else
                {
                    // Cachear resultado negativo por 5 minutos
                    _cache.Set(cacheKey, false, TimeSpan.FromMinutes(5));
                    _logger.LogWarning($"API Key inválida: {MaskApiKey(apiKey)}");
                }

                return isValid;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validando API Key");
                return false;
            }
        }

        public Task<bool> ValidateApiKeyAsync(string apiKey)
        {
            return Task.FromResult(ValidateApiKey(apiKey));
        }

        public Task<bool> ValidateApiKeyAsync(string apiKey, string requiredPermission)
        {
            return Task.FromResult(ValidateApiKey(apiKey, requiredPermission));
        }

        private string MaskApiKey(string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey) || apiKey.Length <= 8)
                return "***";

            return $"{apiKey.Substring(0, 4)}...{apiKey.Substring(apiKey.Length - 4)}";
        }
    }
}