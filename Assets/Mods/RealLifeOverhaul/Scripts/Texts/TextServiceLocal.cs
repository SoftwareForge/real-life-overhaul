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
        public const string StopField = ",\"stop\":[\"\\n\"]";   // LM Studio's and Ollama's chat API alike: stop at the first line break, as a small model writes the card on after its line
        public const int ThoughtOutInRow = 2;           // replies used up by thinking in a row before the reply gets TextServiceRules.ReplyTokens again

        /// <summary>True when the request asks the model not to think: a program on this PC, unless it refused the switch.</summary>
        public static bool ThinkOff(TextProviderInfo p, bool noReasoning) => p != null && p.ThinkOff && !noReasoning;

        /// <summary>
        /// True when the request asks for the short reply: 120 tokens and a stop at the first line break, with the switch on and
        /// the model not found thinking anyway, since a model that thinks would stop inside its thinking. Two replies in a row
        /// empty at the stop count as thinking anyway (TextService), so a model that begins with a line break gets its replies back.
        /// </summary>
        public static bool ShortReply(TextProviderInfo p, bool noReasoning, bool thinksAnyway) => ThinkOff(p, noReasoning) && !thinksAnyway;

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

        /// <summary>
        /// The runner's state on this PC: one line asked ahead at a time, so a worker is always free for a line wanted soon; a
        /// model that thinks despite the switch; a refusal that names no field. Thread-safe. COST: a lock a request.
        /// </summary>
        public sealed class Gate
        {
            private readonly object _lock = new object();
            private int _back, _thoughtOut;
            private bool _unnamed;
            private volatile bool _thinks;

            /// <summary>True once the model was found to think despite the switch: its replies get the full tokens.</summary>
            public bool ThinksAnyway => _thinks;

            /// <summary>The queue's next request; on this PC a line asked ahead only while none is running.</summary>
            public TextJob Take(TextQueue queue, double now, bool quiet, bool local)
            {
                lock (_lock)
                {
                    TextJob job = queue.Take(now, quiet, local && _back > 0);
                    if (job != null && job.Priority == TextPriority.Background)
                    {
                        _back++;
                    }
                    return job;
                }
            }

            /// <summary>A request taken by <see cref="Take"/> has ended, whatever its end.</summary>
            public void Ended(TextJob job)
            {
                if (job.Priority == TextPriority.Background)
                {
                    lock (_lock)
                    {
                        _back = Math.Max(0, _back - 1);
                    }
                }
            }

            /// <summary>Counts a reply used up by thinking (or one that was not); true the once the model is found to think anyway.</summary>
            public bool Thought(bool thoughtOut)
            {
                lock (_lock)
                {
                    _thoughtOut = thoughtOut ? _thoughtOut + 1 : 0;
                    if (_thinks || _thoughtOut < ThoughtOutInRow)
                    {
                        return false;
                    }
                    _thinks = true;
                    return true;
                }
            }

            /// <summary>True the first time a request with the switch is refused without a field named: the switch is then left out to try.</summary>
            public bool Unnamed(bool switchOn)
            {
                lock (_lock)
                {
                    if (!switchOn || _unnamed)
                    {
                        return false;
                    }
                    _unnamed = true;
                    return true;
                }
            }
        }

        /// <summary>True for a refused field that is part of the thinking switch: the reasoning effort or the chat template's.</summary>
        public static bool Reasoning(string param)
        {
            return param != null && (param.IndexOf("reasoning", StringComparison.OrdinalIgnoreCase) >= 0 || param.IndexOf("effort", StringComparison.OrdinalIgnoreCase) >= 0
                                     || param.IndexOf("chat_template", StringComparison.OrdinalIgnoreCase) >= 0 || param.IndexOf("thinking", StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
