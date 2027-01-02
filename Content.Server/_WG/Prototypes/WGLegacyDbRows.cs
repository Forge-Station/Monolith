using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._WG.Prototypes;
using Microsoft.EntityFrameworkCore;

namespace Content.Server._WG.Prototypes;

/// <summary>Rewrites renamed Wolfgate prototype ids in loaded DB rows, so the load that finds them also saves them.</summary>
public static class WGLegacyDbRows
{
    /// <summary>Moves a profile row's species and loadouts onto current ids; true if anything changed.</summary>
    public static bool Update(Profile profile)
    {
        var changed = false;

        var species = WGLegacyPrototypeIds.Resolve(WGLegacyPrototypeIds.Species, profile.Species);
        if (species != profile.Species)
        {
            profile.Species = species;
            changed = true;
        }

        changed |= UpdatePrefix(profile);

        foreach (var loadout in profile.Loadouts.SelectMany(r => r.Groups).SelectMany(g => g.Loadouts))
        {
            var name = WGLegacyPrototypeIds.Resolve(WGLegacyPrototypeIds.Loadouts, loadout.LoadoutName);
            if (name == loadout.LoadoutName)
                continue;

            loadout.LoadoutName = name;
            changed = true;
        }

        return changed;
    }

    /// <summary>Moves the row's other saved ids off the old WF prefix; true if anything changed.</summary>
    private static bool UpdatePrefix(Profile profile)
    {
        var changed = false;

        string Move(string value)
        {
            var current = WGLegacyPrototypeIds.Prefix(value);
            changed |= current != value;
            return current;
        }

        profile.HairName = Move(profile.HairName);
        profile.FacialHairName = Move(profile.FacialHairName);
        profile.ScreamVoice = Move(profile.ScreamVoice);
        profile.LaughVoice = Move(profile.LaughVoice);
        profile.Augments = Move(profile.Augments);
        profile.AugmentUnlocks = Move(profile.AugmentUnlocks);

        // Forge-Change-Start: more columns holding prototype ids.
        profile.Company = Move(profile.Company);
        profile.ChatFont = Move(profile.ChatFont);
        profile.Genitals = Move(profile.Genitals);
        if (profile.SpeechVoice is { } voice)
            profile.SpeechVoice = Move(voice);
        // Forge-Change-End

        foreach (var job in profile.Jobs)
            job.JobName = Move(job.JobName);
        foreach (var antag in profile.Antags)
            antag.AntagName = Move(antag.AntagName);
        foreach (var trait in profile.Traits)
            trait.TraitName = Move(trait.TraitName);

        foreach (var role in profile.Loadouts)
        {
            role.RoleName = Move(role.RoleName);
            foreach (var group in role.Groups)
                group.GroupName = Move(group.GroupName);
        }

        if (profile.Markings is { } markings)
        {
            var raw = markings.RootElement.GetRawText();
            var current = Move(raw);
            if (current != raw)
                profile.Markings = JsonDocument.Parse(current);
        }

        return changed;
    }

    /// <summary>Moves consent toggle rows onto current ids, dropping an old row whose new id is already stored.</summary>
    public static bool Update(ConsentSettings settings)
    {
        var changed = false;
        foreach (var toggle in settings.ConsentToggles.ToList())
        {
            var id = WGLegacyPrototypeIds.Resolve(WGLegacyPrototypeIds.ConsentToggles, toggle.ToggleProtoId);
            if (id == toggle.ToggleProtoId)
                continue;

            if (settings.ConsentToggles.Any(t => t.ToggleProtoId == id))
                settings.ConsentToggles.Remove(toggle);
            else
                toggle.ToggleProtoId = id;

            changed = true;
        }

        return changed;
    }

    /// <summary>Saves rows changed by Update. A failure only logs: the read-time remap still covers those rows.</summary>
    public static async Task Save(DbContext db, ISawmill log, CancellationToken cancel = default)
    {
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateException e)
        {
            log.Warning($"Could not save rows moved off renamed prototype ids; they are remapped on each load instead. {e.Message}");
        }
    }
}
