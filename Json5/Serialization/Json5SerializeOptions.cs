namespace Json5
{
    /// <summary>
    /// Controls how <see cref="Json5Serializer.Serialize{T}"/> renders JSON5 text.
    /// </summary>
    public sealed class Json5SerializeOptions
    {
        /// <summary>
        /// Gets or sets the number of indent characters per level. Zero produces compact output.
        /// </summary>
        public int IndentWidth { get; set; }

        /// <summary>
        /// Gets or sets the character used for indentation. A null character is treated as a space.
        /// </summary>
        public char IndentChar { get; set; } = ' ';

        /// <summary>
        /// Gets or sets a value indicating whether string values without backticks are emitted as raw
        /// backtick strings.
        /// </summary>
        public bool Backticks { get; set; }
    }
}
