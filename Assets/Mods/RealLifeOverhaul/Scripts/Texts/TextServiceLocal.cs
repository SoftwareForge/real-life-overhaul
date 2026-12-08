using System;
using System.Text;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// Your own AI on this PC (LM Studio, Ollama): thinking switched off, a short reply, and a longer wait for a line asked
    /// ahead, since a local model on a busy graphics card is slower than a service. Game-free. COST: none past the request.
    /// </summary>
    public static class TextServiceLocal
    {
        public const int Tokens = 120;                  // tokens a reply may take with thinking off: a line of 200 characters is about 50
        public const double BackgroundTimeOut = 20.0;   // seconds a line asked ahead may take on this PC; the rest keep TextServiceRules.TimeOut

        // Asked of the chat API: OpenAI's field (Ollama reads it) and the chat template's switch (LM Studio, llama.cpp's server).
        public const string ThinkOffFields = ",\"reasoning_effort\":\"none\",\"chat_template_kwargs\":{\"enable_thinking\":false}";
        public const string NoThink = " /no_think";     // Qwen3's own switch, read from the system turn

        /// <summary>True when the request asks the model not to think: a program on this PC, unless it refused the switch.</summary>
        public static bool ThinkOff(TextProviderInfo p, bool noReasoning) => p != null && p.ThinkOff && !noReasoning;

        /// <summary>The system turn with Qwen3's switch added for a model of that name.</summary>
        public static string System(string system, string model)
        {
            return model != null && model.IndexOf("qwen3", StringComparison.OrdinalIgnoreCase) >= 0 ? system + NoThink : system;
        }

        /// <summary>Appends the switch to a chat request's body.</summary>
        public static void Append(StringBuilder t) => t.Append(ThinkOffFields);

        /// <summary>Seconds a request may take: the time left to its deadline, at most 20 s for a line asked ahead on this PC, else at most 6 s.</summary>
        public static double Limit(double deadline, double now, bool local, TextPriority priority)
        {
            return Math.Min(local && priority == TextPriority.Background ? BackgroundTimeOut : TextServiceRules.TimeOut, deadline - now);
        }

        /// <summary>True for a refused field that is part of the thinking switch: the reasoning effort or the chat template's.</summary>
        public static bool Reasoning(string param)
        {
            return param != null && (param.IndexOf("reasoning", StringComparison.OrdinalIgnoreCase) >= 0 || param.IndexOf("effort", StringComparison.OrdinalIgnoreCase) >= 0
                                     || param.IndexOf("chat_template", StringComparison.OrdinalIgnoreCase) >= 0 || param.IndexOf("thinking", StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
