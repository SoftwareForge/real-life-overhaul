using System;
using System.Collections.Generic;
using System.Threading;
using RealLifeOverhaul.Texts;

// LM Studio's loaded context length (TextServiceContext): read from /api/v0/models for the model in use; never delays Ready, never
// stops the service, 0 when unknown. The fake web of the own-AI checks answers; no real service is called.
internal static partial class Program
{
    private const string ContextModel = "meta-llama-3.1-8b-instruct";

    private const string ContextBody = "{\"data\":[{\"id\":\"meta-llama-3.1-8b-instruct\",\"state\":\"loaded\",\"max_context_length\":131072,\"loaded_context_length\":22528},"
                                       + "{\"id\":\"lfm3-1.7b-uncensored\",\"state\":\"not-loaded\",\"max_context_length\":262144}]}";

    private static void TextServiceContextChecks()
    {
        ContextRules();
        ContextRunner();
        ContextAgain();
        ContextHub();
    }

    private static void ContextRules()
    {
        Check(TextServiceContext.Loaded(ContextBody, ContextModel) == 22528 && TextServiceContext.Loaded(ContextBody, "lfm3-1.7b-uncensored") == 0
              && TextServiceContext.Loaded(ContextBody, "nothing-like-it") == 0 && TextServiceContext.Loaded(ContextBody, null) == 0,
            "lm studio's context: the loaded context of the model in use; 0 for a model not loaded or not listed");
        Check(TextServiceContext.Loaded("<html>404</html>", ContextModel) == 0 && TextServiceContext.Loaded(null, ContextModel) == 0 && TextServiceContext.Loaded("", ContextModel) == 0
              && TextServiceContext.Loaded("{\"data\":{}}", ContextModel) == 0 && TextServiceContext.Loaded("{\"data\":[1,\"x\",null]}", ContextModel) == 0
              && TextServiceContext.Loaded("{\"data\":[{\"id\":\"m\",\"state\":\"loaded\"}]}", "m") == 0
              && TextServiceContext.Loaded("{\"data\":[{\"id\":\"m\",\"state\":\"loaded\",\"loaded_context_length\":\"big\"}]}", "m") == 0
              && TextServiceContext.Loaded("{\"data\":[{\"id\":\"m\",\"state\":\"loaded\",\"loaded_context_length\":-5}]}", "m") == 0,
            "lm studio's context unreadable: not JSON, no data, no length or a wrong one is 0, never an error");
        Check(TextServiceContext.Url("http://127.0.0.1:1234/v1") == "http://127.0.0.1:1234/api/v0/models"
              && TextServiceContext.Url("http://127.0.0.1:1234/v1/") == "http://127.0.0.1:1234/api/v0/models"
              && TextServiceContext.Url("http://127.0.0.1:1234/") == "http://127.0.0.1:1234/api/v0/models" && TextServiceContext.Url("http://127.0.0.1:1234") == "http://127.0.0.1:1234/api/v0/models"
              && TextServiceContext.Url("http://localhost:5000/v1") == "http://localhost:5000/api/v0/models" && TextServiceContext.Url(null) == null && TextServiceContext.Url("") == null,
            "lm studio's context: the address is the program's own /api/v0/models, whatever way the base ends");
    }

    private static TextServiceStart ContextStart(TextProvider id, string model = null)
    {
        TextProviderInfo p = TextProviders.Of(id);
        return new TextServiceStart { Provider = p, Base = p.Base, Model = model };
    }

    private static void ContextRunner()
    {
        var logs = new List<string>();
        Action<string> log = s => { lock (logs) { logs.Add(s); } };
        string list = "{\"data\":[{\"id\":\"" + ContextModel + "\"},{\"id\":\"lfm3-1.7b-uncensored\"}]}";
        int contextAsked = 0;
        var web = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Url.EndsWith("/api/v0/models", StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref contextAsked);
                    return Ans(200, ContextBody);
                }
                return Ans(200, list);
            }
        };
        var run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio), web, log);
        Check(run.Context == 0, "lm studio's context: unknown (0) before the service is up");
        run.Start();
        bool known = Until(() => run.Context != 0, 2000);
        Check(known && run.Context == 22528 && run.State == TextServerState.Ready && run.Model == ContextModel && contextAsked == 1 && web.Limit <= (int)(TextServiceRules.ListSeconds * 1000),
            "lm studio's context: with no model named the first listed is used and its loaded context is read once (22528), in the time the list has");
        string said;
        lock (logs) { said = logs.Find(s => s.Contains("tokens of context")); }
        Check(said == "Your own AI: LM Studio runs " + ContextModel + " with 22528 tokens of context." && logs.FindAll(s => s.Contains("context")).Count == 1,
            "lm studio's context: one line in the log for the connect, naming the model and the length");
        run.Dispose();

        // A model the player named: the list is not asked, the context still is.
        contextAsked = 0;
        run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio, ContextModel), web, log);
        run.Start();
        Until(() => run.Context != 0, 2000);
        Check(run.Context == 22528 && run.State == TextServerState.Ready && contextAsked == 1, "lm studio's context: a model the player named has its context read too");
        run.Dispose();
        run.Start();
        Until(() => contextAsked == 2, 2000);
        Check(run.Context == 22528 && contextAsked == 2, "lm studio's context: read again when the service is started again");
        run.Dispose();
        run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio, "lfm3-1.7b-uncensored"), web, log);
        run.Start();
        Until(() => contextAsked == 3, 2000);
        Thread.Sleep(50);
        Check(run.Context == 0 && run.State == TextServerState.Ready, "lm studio's context: another model, not loaded, has none (0), and the service is still ready");
        run.Dispose();

        // A change on the program's side between two starts: the old value is not kept.
        int length = 8192;
        var changing = new PretendWeb
        {
            Answer = (r, ms) => r.Url.EndsWith("/api/v0/models", StringComparison.Ordinal)
                ? (length > 0 ? Ans(200, "{\"data\":[{\"id\":\"m\",\"state\":\"loaded\",\"loaded_context_length\":" + length + "}]}") : Ans(404, "<html>404</html>"))
                : Ans(200, "{\"data\":[{\"id\":\"m\"}]}")
        };
        run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio, "m"), changing, log);
        run.Start();
        Until(() => run.Context == 8192, 2000);
        bool first = run.Context == 8192;
        run.Dispose();
        length = 0;
        run.Start();
        Until(() => changing.Sent.FindAll(s => s.Url.EndsWith("/api/v0/models", StringComparison.Ordinal)).Count == 2, 2000);
        Thread.Sleep(50);
        Check(first && run.Context == 0 && run.State == TextServerState.Ready, "lm studio's context: a read that fails on the next start leaves 0, never the old value");
        run.Dispose();

        ContextFails(log, logs);
    }

    private static void ContextFails(Action<string> log, List<string> logs)
    {
        var missing = new PretendWeb { Answer = (r, ms) => r.Url.EndsWith("/api/v0/models", StringComparison.Ordinal) ? Ans(404, "<html>404</html>") : Ans(200, "{\"data\":[{\"id\":\"m\"}]}") };
        var run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio), missing, log);
        run.Start();
        bool ready = Until(() => run.State == TextServerState.Ready && missing.Sent.Exists(s => s.Url.EndsWith("/api/v0/models", StringComparison.Ordinal)), 2000);
        Thread.Sleep(50);
        Check(ready && run.Context == 0 && run.State == TextServerState.Ready && !run.Resting && run.Fault == TextFault.None && logs.Exists(s => s.Contains("context unknown, 4096 assumed")),
            "lm studio's context: an answer of 404 leaves it unknown (0); the service is ready, not resting, and the log says 4096 is assumed");
        run.Dispose();
        foreach (string how in new[] { "throws", "none", "empty" })
        {
            var odd = new PretendWeb
            {
                Answer = (r, ms) =>
                {
                    if (!r.Url.EndsWith("/api/v0/models", StringComparison.Ordinal))
                    {
                        return Ans(200, "{\"data\":[{\"id\":\"m\"}]}");
                    }
                    if (how == "throws")
                    {
                        throw new InvalidOperationException("boom");
                    }
                    return how == "none" ? new TextWebAnswer { TimedOut = true, Failure = "no answer" } : Ans(200, "{}");
                }
            };
            run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio), odd, log);
            run.Start();
            Until(() => odd.Sent.Exists(s => s.Url.EndsWith("/api/v0/models", StringComparison.Ordinal)), 2000);
            Thread.Sleep(50);
            Check(run.Context == 0 && run.State == TextServerState.Ready && !run.Resting && run.Fault == TextFault.None,
                "lm studio's context: a read that " + how + " leaves it unknown; the service neither stops nor rests");
            run.Dispose();
        }

        // Ready is not held back by a slow answer for the context.
        var gate = new ManualResetEventSlim(false);
        var slow = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (!r.Url.EndsWith("/api/v0/models", StringComparison.Ordinal))
                {
                    return Ans(200, "{\"data\":[{\"id\":\"" + ContextModel + "\"}]}");
                }
                gate.Wait(3000);
                return Ans(200, ContextBody);
            }
        };
        run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio), slow, log);
        run.Start();
        bool readyFirst = Until(() => run.State == TextServerState.Ready, 1000) && run.Context == 0;
        gate.Set();
        Until(() => run.Context == 22528, 2000);
        Check(readyFirst && run.Context == 22528, "lm studio's context: the service is ready while the context is still being asked, and has it once the answer comes");
        run.Dispose();

        // Ollama and the services on the web never ask for it.
        int asked = 0;
        var other = new PretendWeb
        {
            Answer = (r, ms) =>
            {
                if (r.Url.Contains("/api/v0/"))
                {
                    Interlocked.Increment(ref asked);
                }
                return Ans(200, "{\"data\":[{\"id\":\"qwen3:4b\"}]}");
            }
        };
        run = new TextService(new TextQueue(), ContextStart(TextProvider.Ollama), other, log);
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        Thread.Sleep(100);
        Check(run.State == TextServerState.Ready && run.Context == 0 && asked == 0, "lm studio's context: Ollama never asks for it");
        run.Dispose();
        run = new TextService(new TextQueue(), new TextServiceStart { Provider = TextProviders.Of(TextProvider.Groq), Base = TextProviders.Of(TextProvider.Groq).Base, Key = ServiceKey }, other, log);
        run.Start();
        Until(() => run.State == TextServerState.Ready, 2000);
        Thread.Sleep(100);
        Check(run.Context == 0 && asked == 0, "lm studio's context: a service on the web never asks for it");
        run.Dispose();
    }

    // The context asked once more after the first answered request when the connect found none: LM Studio loads a model on its first request.
    private sealed class ContextWeb : ITextWeb
    {
        public Func<int, TextWebAnswer> Context;   // the answer of the nth context GET (1-based)
        public int Gets, Others;

        public TextWebAnswer Send(TextWebRequest r, int timeoutMs)
        {
            if (r.Url.EndsWith("/api/v0/models", StringComparison.Ordinal))
            {
                return Context(Interlocked.Increment(ref Gets));
            }
            Interlocked.Increment(ref Others);
            return r.Method == "GET" ? Ans(200, "{\"data\":[{\"id\":\"" + ContextModel + "\"}]}") : Ans(200, "{\"choices\":[{\"message\":{\"content\":\"On my way.\"}}]}");
        }
    }

    // Starts the service, waits for the connect's read, answers three requests one by one, stops it and tells the GETs asked in all.
    private static int ContextGets(ContextWeb web, TextProvider id, Action<TextService> between, out TextService run, List<string> logs)
    {
        Action<string> log = s => { lock (logs) { logs.Add(s); } };
        var q = new TextQueue();
        TextService svc = new TextService(q, ContextStart(id, null), web, log);
        run = svc;
        svc.Start();
        Until(() => svc.State == TextServerState.Ready && (id != TextProvider.LmStudio || logs.Exists(s => s.Contains("context"))), 3000);
        between?.Invoke(svc);
        for (int i = 0; i < 3; i++)
        {
            TextJob job = ServiceJob(q, "c" + i, 20);
            svc.Nudge();
            Until(() => job.State == TextJobState.Written, 3000);
        }
        if (id == TextProvider.LmStudio)
        {
            Until(() => web.Gets >= 2 || svc.Context != 0, 300);   // the extra read has no sign to wait on when it finds nothing: given a moment
        }
        svc.Dispose();
        return web.Gets;
    }

    private static void ContextAgain()
    {
        const string loadedLater = "{\"data\":[{\"id\":\"" + ContextModel + "\",\"state\":\"loaded\",\"loaded_context_length\":22528}]}";
        const string notLoaded = "{\"data\":[{\"id\":\"" + ContextModel + "\",\"state\":\"not-loaded\"}]}";
        var logs = new List<string>();
        var web = new ContextWeb { Context = n => Ans(200, n == 1 ? notLoaded : loadedLater) };
        int gets = ContextGets(web, TextProvider.LmStudio, r => Check(r.Context == 0, "lm studio's context again: none at connect (not loaded yet)"), out TextService run, logs);
        Check(gets == 2 && run.Context == 22528 && logs.FindAll(s => s.Contains("22528 tokens")).Count == 1 && logs.FindAll(s => s.Contains("unknown")).Count == 1,
            "lm studio's context again: not loaded at connect, loaded after the first answer: 22528, exactly 2 GETs over three answers, the unknown line then the found one (" + gets + " GETs)");

        logs = new List<string>();
        web = new ContextWeb { Context = n => Ans(404, "<html>404</html>") };
        gets = ContextGets(web, TextProvider.LmStudio, null, out run, logs);
        Check(gets == 2 && run.Context == 0 && web.Others >= 3 && logs.FindAll(s => s.Contains("context")).Count == 1,
            "lm studio's context again: a 404 both times leaves 0 with exactly 2 GETs over three answers, one log line (" + gets + " GETs)");

        logs = new List<string>();
        web = new ContextWeb { Context = n => Ans(200, loadedLater) };
        gets = ContextGets(web, TextProvider.LmStudio, null, out run, logs);
        Check(gets == 1 && run.Context == 22528, "lm studio's context again: a context found at connect is asked once, never again (" + gets + " GETs)");

        logs = new List<string>();
        web = new ContextWeb { Context = n => Ans(200, loadedLater) };
        gets = ContextGets(web, TextProvider.Ollama, null, out run, logs);
        Check(gets == 0 && run.Context == 0 && web.Others >= 3, "lm studio's context again: Ollama never asks (" + gets + " GETs)");

        ContextAnsweredEarly(notLoaded, loadedLater);

        // A restart of the same service: the old length is gone as soon as it starts, and the new read finds none.
        var gate = new ManualResetEventSlim(false);
        var restart = new ContextWeb
        {
            Context = n =>
            {
                if (n == 1)
                {
                    return Ans(200, loadedLater);
                }
                gate.Wait(3000);
                return Ans(404, "<html>404</html>");
            }
        };
        run = new TextService(new TextQueue(), ContextStart(TextProvider.LmStudio), restart, s => { });
        run.Start();
        Until(() => run.Context == 22528, 2000);
        bool had = run.Context == 22528;
        run.Dispose();
        run.Start();
        bool goneAtStart = run.Context == 0;
        Until(() => restart.Gets == 2, 2000);
        bool goneWhileAsking = run.Context == 0;
        gate.Set();
        run.Dispose();
        Check(had && goneAtStart && goneWhileAsking && run.Context == 0, "lm studio's context again: a restart of the same service forgets the old length at once, and a failed read leaves none");
    }

    // The other worker answers a request while the connect's read is still out: that read, finding none, asks the one more time itself.
    private static void ContextAnsweredEarly(string notLoaded, string loadedLater)
    {
        var held = new ManualResetEventSlim(false);
        var web = new ContextWeb
        {
            Context = n =>
            {
                if (n == 1)
                {
                    held.Wait(5000);
                    return Ans(200, notLoaded);
                }
                return Ans(200, loadedLater);
            }
        };
        var q = new TextQueue();
        var run = new TextService(q, ContextStart(TextProvider.LmStudio), web, s => { });
        run.Start();
        bool asking = Until(() => web.Gets == 1, 3000);
        TextJob job = ServiceJob(q, "early", 20);
        run.Nudge();
        bool early = Until(() => job.State == TextJobState.Written, 3000) && web.Gets == 1 && run.Context == 0;
        held.Set();
        bool found = Until(() => run.Context == 22528, 3000);
        TextJob later = ServiceJob(q, "later", 20);
        run.Nudge();
        Until(() => later.State == TextJobState.Written, 3000);
        run.Dispose();
        Check(asking && early && found && web.Gets == 2,
            "lm studio's context again: an answer that comes while the connect's read is still out is not lost: the second GET finds the context, exactly 2 GETs (" + web.Gets + " GETs)");
    }

    private static void ContextHub()
    {
        var hub = new TextsHub(new TextQueue(), new TextQueue());
        Check(hub.ServiceContext == 0 && hub.ServiceProvider == TextProvider.Off, "lm studio's context, the hub: with no service the context is 0 and the provider is Off");
        var service = new PretendService { Context = 22528, Provider = TextProviders.Of(TextProvider.LmStudio) };
        hub.Service = service;
        Check(hub.ServiceContext == 22528 && hub.ServiceProvider == TextProvider.LmStudio, "lm studio's context, the hub: the service's context and provider are told");
        service.Provider = null;
        Check(hub.ServiceProvider == TextProvider.Off, "lm studio's context, the hub: a service naming no provider is Off");
        hub.Service = null;
        Check(hub.ServiceContext == 0, "lm studio's context, the hub: switched to no service, the context is 0 again");
    }
}
