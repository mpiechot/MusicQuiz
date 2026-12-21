#nullable enable

using Newtonsoft.Json;

namespace Musicmania.Data
{
    /// <summary>Reads quiz data into the shared data models.</summary>
    public static class QuizJson
    {
        /// <summary>Reads a JSON document and rejects an empty or null result.</summary>
        /// <typeparam name="T">The type represented by the document.</typeparam>
        /// <param name="json">The JSON document.</param>
        /// <returns>The deserialized data.</returns>
        public static T Deserialize<T>(string json)
            where T : class
        {
            return JsonConvert.DeserializeObject<T>(json)
                ?? throw new JsonSerializationException("The quiz data is empty.");
        }
    }
}
