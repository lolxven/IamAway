using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Dalamud.Game.Chat;
using Dalamud.Game.Command;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace IAmAway;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/iamaway";
    private const uint AfkStatusId = 17; // "Away from Keyboard" online status

    private readonly IDalamudPluginInterface pi;
    private readonly ICommandManager commands;
    private readonly IChatGui chat;
    private readonly IFramework framework;
    private readonly IObjectTable objects;
    private readonly IPluginLog log;

    private readonly WindowSystem windows = new("IAmAway");
    private readonly ConfigWindow window;
    private readonly Dictionary<string, DateTime> lastReply = new();
    private readonly CancellationTokenSource cts = new();

    public Configuration Config { get; }

    public Plugin(IDalamudPluginInterface pi, ICommandManager commands, IChatGui chat,
                  IFramework framework, IObjectTable objects, IPluginLog log)
    {
        this.pi = pi;
        this.commands = commands;
        this.chat = chat;
        this.framework = framework;
        this.objects = objects;
        this.log = log;

        Config = pi.GetPluginConfig() as Configuration ?? new Configuration();
        if (Config.Messages.Count == 0)
            Config.Messages.Add("I'm away from my PC right now. I'll reply when I'm back!");

        window = new ConfigWindow(this);
        windows.AddWindow(window);

        commands.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open settings. Also: /iamaway on | off | toggle"
        });

        pi.UiBuilder.Draw += windows.Draw;
        pi.UiBuilder.OpenConfigUi += window.Toggle;
        pi.UiBuilder.OpenMainUi += window.Toggle;
        chat.ChatMessage += OnChat;
    }

    public void Save() => pi.SavePluginConfig(Config);

    public void SetEnabled(bool value)
    {
        Config.Enabled = value;
        lastReply.Clear();
        Save();
        chat.Print($"I Am Away is now {(value ? "ON" : "OFF")}.");
    }

    private void OnCommand(string command, string args)
    {
        switch (args.Trim().ToLowerInvariant())
        {
            case "on": SetEnabled(true); break;
            case "off": SetEnabled(false); break;
            case "toggle": SetEnabled(!Config.Enabled); break;
            default: window.Toggle(); break;
        }
    }

    private bool CanReply() =>
        Config.Enabled &&
        (!Config.OnlyWhenAfk || objects.LocalPlayer?.OnlineStatus.RowId == AfkStatusId);

    private void OnChat(IHandleableChatMessage msg)
    {
        if (msg.LogKind != XivChatType.TellIncoming || !CanReply())
            return;

        var player = msg.Sender.Payloads.OfType<PlayerPayload>().FirstOrDefault();
        if (player == null)
            return;

        var target = $"{player.PlayerName}@{player.World.Value.Name.ExtractText()}";
        var now = DateTime.UtcNow;
        if (lastReply.TryGetValue(target, out var last) &&
            now - last < TimeSpan.FromMinutes(Config.CooldownMinutes))
            return;

        var usable = Config.Messages.Where(m => !string.IsNullOrWhiteSpace(m)).ToList();
        if (usable.Count == 0)
            return;

        var text = Config.RandomMessage
            ? usable[Random.Shared.Next(usable.Count)]
            : Config.Messages.ElementAtOrDefault(Config.SelectedMessage);
        if (string.IsNullOrWhiteSpace(text))
            text = usable[0];

        lastReply[target] = now;
        var line = $"/tell {target} {text.ReplaceLineEndings(" ")}";

        // Short random delay, then re-check in case you came back or turned it off.
        _ = framework.RunOnTick(
            () => { if (CanReply()) Send(line); },
            TimeSpan.FromSeconds(2 + Random.Shared.NextDouble() * 3),
            cancellationToken: cts.Token);
    }

    private unsafe void Send(string line)
    {
        var length = Encoding.UTF8.GetByteCount(line);
        if (length > 500)
        {
            log.Warning("Reply not sent: {Length} bytes is over the 500 byte chat limit.", length);
            return;
        }

        var str = Utf8String.FromString(line);
        try
        {
            UIModule.Instance()->ProcessChatBoxEntry(str);
        }
        finally
        {
            str->Dtor(true);
        }
    }

    public void Dispose()
    {
        chat.ChatMessage -= OnChat;
        cts.Cancel();
        cts.Dispose();
        pi.UiBuilder.Draw -= windows.Draw;
        pi.UiBuilder.OpenConfigUi -= window.Toggle;
        pi.UiBuilder.OpenMainUi -= window.Toggle;
        commands.RemoveHandler(Command);
        windows.RemoveAllWindows();
    }
}
