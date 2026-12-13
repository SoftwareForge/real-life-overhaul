using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// How many tokens of call history a service's card may carry: by the context LM Studio loaded, none for Ollama (it keeps a small
    /// default window), a flat figure for every cloud service. Game-free.
    /// </summary>
    public static class TextCallBudget
    {
        public const int Unknown = TextServiceContext.Assumed;   // tokens of context taken for LM Studio when it is not known
        public const int Most = 12000;                           // tokens at most, whatever the context
        public const int Overhead = 500;                         // tokens kept for the rest of the card and the reply
        public const int Cloud = 4000;                           // tokens for a service that is not LM Studio or Ollama

        /// <summary>The tokens of call history the service's card may carry; <paramref name="loadedContext"/> 0 when not known.</summary>
        public static int Tokens(TextProvider provider, int loadedContext)
        {
            switch (provider)
            {
                case TextProvider.Off:
                case TextProvider.Ollama:
                    return 0;
                case TextProvider.LmStudio:
                    return Math.Max(0, Math.Min(Most, (loadedContext > 0 ? loadedContext : Unknown) / 2) - Overhead);
                default:
                    return Cloud;
            }
        }
    }
}
