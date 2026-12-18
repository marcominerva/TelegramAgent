using System.Text.Json;

namespace TelegramAgent.Extensions;

public static class HttpRequestExtensions
{
    extension(HttpRequest request)
    {
        /// <summary>
        /// Reads the request body as JSON and returns the deserialized object of type <typeparamref name="T"/>.
        /// The request body position is reset to allow downstream middleware to read it again.
        /// </summary>
        /// <typeparam name="T">The type to deserialize the JSON into.</typeparam>
        /// <param name="options">Optional JSON serializer options.</param>
        /// <returns>The deserialized object of type <typeparamref name="T"/>.</returns>
        public async Task<T?> ReadAsJsonAsync<T>(JsonSerializerOptions? options = null)
        {
            request.Body.Position = 0;
            var result = await request.ReadFromJsonAsync<T>(options);

            // Reset the request body position to allow downstream middleware to read it again.
            request.Body.Position = 0;

            return result;
        }
    }
}
