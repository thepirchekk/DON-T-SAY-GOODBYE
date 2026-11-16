using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public sealed class CheckpointStore
{
    public enum LoadStatus { Missing, Valid, Damaged }

    private const int CurrentVersion = 2;
    private const int MaximumBytes = 32768;
    private static readonly HashSet<string> DangerChoices = new(StringComparer.Ordinal) { "D06-В", "D08-В", "D10-В" };
    private readonly string path;

    public CheckpointStore(string path) => this.path = path;

    public LoadStatus Load(out SessionData data)
    {
        data = null;
        try
        {
            if (!File.Exists(path))
                return LoadStatus.Missing;
            if (new FileInfo(path).Length > MaximumBytes)
                return LoadStatus.Damaged;

            var json = JObject.Parse(File.ReadAllText(path));
            if (json["schemaVersion"]?.Type != JTokenType.Integer || json["phase"]?.Type != JTokenType.Integer)
                return LoadStatus.Damaged;

            int version = (int)json["schemaVersion"];
            var phase = (GameState)(int)json["phase"];
            if (version is not (1 or CurrentVersion) || phase is not (GameState.Investigation or GameState.Finale))
                return LoadStatus.Damaged;

            bool finale = phase == GameState.Finale;
            if (!CheckFlags(json, finale))
                return LoadStatus.Damaged;

            var saved = JsonUtility.FromJson<SessionData>(json.ToString(Formatting.None));
            data = Snapshot(saved, phase);
            if (version == 1)
            {
                data.invitationHeard = false;
                data.withdrewOnce = false;
                data.dangerAskedIds.Clear();
            }
            return LoadStatus.Valid;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            JsonException or ArgumentException or OverflowException or InvalidCastException)
        {
            Debug.LogWarning("Checkpoint: ReadFailed");
            return LoadStatus.Damaged;
        }
    }

    public bool Save(SessionData checkpoint)
    {
        string temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(checkpoint, true));
            using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Debug.LogWarning("Checkpoint: WriteFailed");
            DeleteFile(temporary);
            return false;
        }
    }

    public void Clear() => DeleteFile(path);

    public static SessionData Snapshot(SessionData original, GameState phase)
    {
        bool finale = phase == GameState.Finale;
        var data = new SessionData
        {
            schemaVersion = CurrentVersion,
            phase = phase,
            dateExposed = finale,
            nicknameExposed = finale,
            ruleExposed = finale,
            ritualStep = RitualStep.Preamble
        };
        if (phase is GameState.Investigation or GameState.Finale)
        {
            data.disputedClaims.Add(new JournalClaim("N1", "Эхо", "Десятого ноября. Девяносто восьмого. Я запомнила дату"));
            data.disputedClaims.Add(new JournalClaim("N2", "Эхо", "Он называл меня Ласточкой"));
        }
        if (finale)
        {
            data.readNoteIds.AddRange(new[] { "N1", "N2", "N3" });
            data.disputedClaims.Add(new JournalClaim("N3", "Эхо", "Если попрощаешься, Анна исчезнет"));
            data.invitationHeard = original.invitationHeard;
            data.withdrewOnce = original.withdrewOnce;
            if (original.dangerAskedIds != null)
            {
                foreach (string id in original.dangerAskedIds)
                {
                    if (DangerChoices.Contains(id) && !data.dangerAskedIds.Contains(id))
                        data.dangerAskedIds.Add(id);
                }
            }
        }
        return data;
    }

    private static bool CheckFlags(JObject json, bool expected)
    {
        foreach (string name in new[] { "dateExposed", "nicknameExposed", "ruleExposed" })
        {
            var token = json[name];
            if (token?.Type != JTokenType.Boolean || (bool)token != expected)
                return false;
        }
        foreach (string name in new[] { "invitationHeard", "withdrewOnce" })
        {
            if (json[name] is JToken token && token.Type != JTokenType.Boolean)
                return false;
        }
        return json["dangerAskedIds"] is null or JArray;
    }

    private static void DeleteFile(string file)
    {
        try { File.Delete(file); }
        catch (DirectoryNotFoundException) { }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning("Checkpoint: DeleteFailed");
        }
    }
}
