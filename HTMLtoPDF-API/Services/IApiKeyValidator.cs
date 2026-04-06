using System.Threading.Tasks;

namespace HTMLtoPDF.API.Services
{
    public interface IApiKeyValidator
    {
        Task<bool> ValidateApiKeyAsync(string apiKey);
        Task<bool> ValidateApiKeyAsync(string apiKey, string requiredPermission);
        bool ValidateApiKey(string apiKey);
        bool ValidateApiKey(string apiKey, string requiredPermission);
    }
}