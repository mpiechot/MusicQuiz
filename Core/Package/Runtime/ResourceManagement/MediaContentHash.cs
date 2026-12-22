#nullable enable

namespace Musicmania.ResourceManagement
{
    /// <summary>
    ///     Identifies the contents of a local media file by its canonical SHA-256 digest.
    /// </summary>
    public readonly struct MediaContentHash
    {
        private readonly string? value;

        private MediaContentHash(string value) => this.value = value;

        /// <summary>
        ///     Parses the lowercase digest stored in a media resource key.
        /// </summary>
        /// <param name="text">The digest in hexadecimal form.</param>
        /// <param name="hash">The parsed digest when valid.</param>
        /// <returns>Whether the value is a canonical SHA-256 digest.</returns>
        public static bool TryParse(string? text, out MediaContentHash hash)
        {
            hash = default;
            if (text == null || text.Length != 64)
            {
                return false;
            }

            foreach (var character in text)
            {
                if (character is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
                {
                    return false;
                }
            }

            hash = new MediaContentHash(text);
            return true;
        }

        /// <inheritdoc />
        public override string ToString() => value ?? string.Empty;
    }
}
