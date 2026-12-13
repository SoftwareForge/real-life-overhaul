using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// LM Studio's loaded context length for the model in use, read from its own model list (GET /api/v0/models), which the
    /// OpenAI-style /v1 list lacks. Never throws: what cannot be read is 0 (unknown). Game-free. COST: one small request when the
    /// service comes up, on a worker thread.
    /// </summary>
    public static class TextServiceContext
    {
        public const int Assumed = 4096;   // tokens taken for a context that is not known

        /// <summary>The address of LM Studio's own model list for an OpenAI-style base such as http://127.0.0.1:1234/v1; null for none.</summary>
        public static string Url(string baseUrl)
        {
            if (string.IsNullOrEmpty(baseUrl))
            {
                return null;
            }
            string root = baseUrl.TrimEnd('/');
            if (root.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
            {
                root = root.Substring(0, root.Length - 3).TrimEnd('/');
            }
            return root.Length > 0 ? root + "/api/v0/models" : null;
        }

        /// <summary>The loaded context length of the entry for <paramref name="model"/> that is loaded; 0 when absent or unreadable.</summary>
        public static int Loaded(string body, string model)
        {
            if (model == null || !(TextJsonTree.At(TextJsonTree.Read(body), "data") is List<object> data))
            {
                return 0;
            }
            for (int i = 0; i < data.Count; i++)
            {
                if (TextJsonTree.Text(data[i], "id") != model || TextJsonTree.Text(data[i], "state") != "loaded")
                {
                    continue;
                }
                double n = TextJsonTree.Number(data[i], "loaded_context_length");
                return n >= 1 && n <= int.MaxValue ? (int)n : 0;
            }
            return 0;
        }

        /// <summary>Asks LM Studio for the context of <paramref name="model"/>, within the time the model list has; 0 on any failure.</summary>
        public static int Read(ITextWeb web, string baseUrl, string model)
        {
            try
            {
                string url = Url(baseUrl);
                if (url == null)
                {
                    return 0;
                }
                TextWebAnswer a = web.Send(new TextWebRequest { Method = "GET", Url = url, Body = null }, (int)(TextServiceRules.ListSeconds * 1000));
                return a != null && a.Status == 200 ? Loaded(a.Body, model) : 0;
            }
            catch (Exception)
            {
                return 0;   // nothing here may stop or rest the service
            }
        }

        /// <summary>The log line for a connect: the context found, or that none is known.</summary>
        public static string Said(string service, string model, int context)
        {
            return context > 0
                ? "Your own AI: " + service + " runs " + model + " with " + context.ToString(CultureInfo.InvariantCulture) + " tokens of context."
                : "Your own AI: " + service + " runs " + model + ", context unknown, " + Assumed.ToString(CultureInfo.InvariantCulture) + " assumed.";
        }
    }
}
