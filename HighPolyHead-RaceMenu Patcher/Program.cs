using System;
using System.Collections.Generic;
using System.Linq;
using Mutagen.Bethesda;
using Mutagen.Bethesda.FormKeys.SkyrimSE;
using Mutagen.Bethesda.Synthesis;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using System.Threading.Tasks;
using Noggog;

namespace HighPolyHeadUpdateRaces
{
    public class Program
    {
        public static async Task<int> Main(string[] args)
        {
            return await SynthesisPipeline.Instance
                .AddPatch<ISkyrimMod, ISkyrimModGetter>(RunPatch)
                .SetTypicalOpen(GameRelease.SkyrimSE, "High Poly Head - RaceMenu Patcher.esp")
                .Run(args);
        }
        
        private static readonly ModKey ModKey = ModKey.FromNameAndExtension("High Poly Head.esm");
        private static readonly FormKey PlayerFormKey = new FormKey(Skyrim.ModKey, 0x000007);
        private static readonly HashSet<ModKey> VanillaMasters = new()
        {
            Skyrim.ModKey,
            Update.ModKey,
            Dawnguard.ModKey,
            HearthFires.ModKey,
            Dragonborn.ModKey,
        };
        private const string HighPolyHeadPrefix = "00KLH_";

        private static bool CoversPlayableHeadPart(
            IHeadPartGetter vanillaPart, IHeadPartGetter replacementPart, ILinkCache linkCache)
        {
            const HeadPart.Flag sexFlags = HeadPart.Flag.Male | HeadPart.Flag.Female;
            var vanillaSexes = vanillaPart.Flags & sexFlags;
            if (!replacementPart.Flags.HasFlag(HeadPart.Flag.Playable)
                || vanillaSexes == 0
                || (replacementPart.Flags & vanillaSexes) != vanillaSexes)
            {
                return false;
            }

            if (!vanillaPart.ValidRaces.TryResolve(linkCache, out var vanillaRaces)
                || !replacementPart.ValidRaces.TryResolve(linkCache, out var replacementRaces)
                || vanillaRaces.Items is not { Count: > 0 } vanillaRaceItems
                || replacementRaces.Items is not { Count: > 0 } replacementRaceItems)
            {
                return false;
            }

            var replacementRaceKeys = replacementRaceItems.Select(race => race.FormKey).ToHashSet();
            return vanillaRaceItems.All(race =>
                replacementRaceKeys.Contains(race.FormKey) && linkCache.TryResolve<IRaceGetter>(race.FormKey, out _));
        }

        private static void RunPatch(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
        {
            if (!state.LoadOrder.ContainsKey(ModKey))
            {
                throw new Exception("You need High Poly Head mod installed for this patch to do anything.");
            }
            
            Console.WriteLine("Running Test!");
            
            // Dictionary containing correlation between vanilla headparts to the HPH equivalent
            var vanillaToHphParts = new Dictionary<IFormLinkGetter<IHeadPartGetter>, IFormLinkGetter<IHeadPartGetter>>();
            // Dictionary of the Race record headparts NPCs inherit that need replacing in the presets
            var raceHeadPartsMale = new Dictionary<IFormLinkGetter<IRaceGetter>, HashSet<IFormLinkGetter<IHeadPartGetter>>>();
            var raceHeadPartsFemale = new Dictionary<IFormLinkGetter<IRaceGetter>, HashSet<IFormLinkGetter<IHeadPartGetter>>>();
            var racePresetKeys = new HashSet<FormKey>();
            
            var headParts = state.LoadOrder.PriorityOrder.OnlyEnabled().HeadPart().WinningOverrides().ToList();
            var vanillaPartsByIdAndType = headParts
                .Where(part => VanillaMasters.Contains(part.FormKey.ModKey) && !string.IsNullOrEmpty(part.EditorID) && part.Type.HasValue)
                .ToLookup(part => (EditorId: part.EditorID!.ToUpperInvariant(), part.Type));
            var hphPartsByIdAndType = headParts
                .Where(part => part.FormKey.ModKey == ModKey
                    && part.EditorID is { } editorId
                    && editorId.Length > HighPolyHeadPrefix.Length
                    && editorId.StartsWith(HighPolyHeadPrefix, StringComparison.OrdinalIgnoreCase)
                    && part.Type.HasValue)
                .ToLookup(part => (EditorId: part.EditorID![HighPolyHeadPrefix.Length..].ToUpperInvariant(), part.Type));

            foreach (var hphParts in hphPartsByIdAndType)
            {
                var vanillaParts = vanillaPartsByIdAndType[hphParts.Key].ToList();
                if (vanillaParts.Count == 0) continue;
                if (vanillaParts.Count > 1 || hphParts.Count() > 1)
                {
                    Console.WriteLine($"Skipping ambiguous head-part match for {vanillaParts[0].EditorID} ({hphParts.Key.Type}).");
                    continue;
                }

                var vanillaPart = vanillaParts[0];
                var replacementPart = hphParts.Single();
                vanillaToHphParts.Add(vanillaPart.ToLinkGetter(), replacementPart.ToLinkGetter());
                if (!vanillaPart.Flags.HasFlag(HeadPart.Flag.Playable)
                    || !CoversPlayableHeadPart(vanillaPart, replacementPart, state.LinkCache))
                {
                    continue;
                }

                var vanillaOverride = state.PatchMod.HeadParts.GetOrAddAsOverride(vanillaPart);
                vanillaOverride.Flags &= ~HeadPart.Flag.Playable;
            }

            foreach (var raceRecord in state.LoadOrder.PriorityOrder.OnlyEnabled().Race().WinningOverrides())
            {
                if (raceRecord.HeadData == null)
                {
                    continue;
                }

                if (raceRecord.EditorID == null)
                {
                    continue;
                }

                // additional logic by ra2phoenix

                // exit if it does not have the Playable race flag UNLESS: has the FaceGen race flag AND it has a
                // race morph entry (these are always vanilla races generally so don't need to check what it is)
                // also do not process (DremoraRace, SnowElfRace, DLC1NordRace, DLC2DremoraRace, DLC2MiraakRace)
                if (!raceRecord.Flags.HasFlag(Race.Flag.Playable))
                {
                    if (!raceRecord.Flags.HasFlag(Race.Flag.FaceGenHead) ||
                        (raceRecord.MorphRace.IsNull))
                    {
                        continue;
                    }
                }

                if(raceRecord.Equals(Skyrim.Race.DremoraRace)
                        || raceRecord.EditorID == "SnowElfRace"
                        || raceRecord.EditorID == "DLC1NordRace"
                        || raceRecord.EditorID == "DLC2DremoraRace"
                        || raceRecord.EditorID == "DLC2MiraakRace")
                {
                    continue;
                }

                // end additional logic

                if (raceRecord.HeadData.Male is { } maleHeadData)
                {
                    foreach (var preset in maleHeadData.RacePresets)
                        racePresetKeys.Add(preset.FormKey);
                }
                if (raceRecord.HeadData.Female is { } femaleHeadData)
                {
                    foreach (var preset in femaleHeadData.RacePresets)
                        racePresetKeys.Add(preset.FormKey);
                }

                var hasMaleOverride = false;
                var hasFemaleOverride = false;
                if (raceRecord.HeadData.Male != null)
                {
                    // male first
                    foreach (var raceHead in raceRecord.HeadData.Male.HeadParts)
                    {
                        if (!raceHead.Head.TryResolve(state.LinkCache, out var head2)) continue;
                        if (!vanillaToHphParts.ContainsKey(head2.ToLinkGetter())) continue;
                        hasMaleOverride = true;
                        break;
                    }
                }
                if (raceRecord.HeadData.Female != null)
                {
                    foreach (var raceHead in raceRecord.HeadData.Female.HeadParts)
                    {
                        if (!raceHead.Head.TryResolve(state.LinkCache, out var head2)) continue;
                        if (!vanillaToHphParts.ContainsKey(head2.ToLinkGetter())) continue;
                        hasFemaleOverride = true;
                        break;
                    }
                }
                if(!hasFemaleOverride && !hasMaleOverride)
                {
                    continue;
                }
                
                var raceOverride = raceRecord.DeepCopy();
                var changed = false;

                if (raceOverride.HeadData != null )
                {
                    var raceFormLinkGetter = raceOverride.ToLinkGetter();
                    if( raceOverride.HeadData.Female != null)
                    {
                        foreach (var raceHead in raceOverride.HeadData.Female.HeadParts)
                        {
                            if (!raceHead.Head.TryResolve(state.LinkCache, out var head2)) continue;
                            if (!vanillaToHphParts.TryGetValue(head2.ToLinkGetter(), out var part)) continue;
                            raceHeadPartsFemale.GetOrAdd(raceFormLinkGetter).Add(head2.ToLinkGetter());
                            changed = true;
                            raceHead.Head.SetTo(part);
                        }
                    }
                    if (raceOverride.HeadData.Male != null)
                    {
                        foreach (var raceHead in raceOverride.HeadData.Male.HeadParts)
                        {
                            if (!raceHead.Head.TryResolve(state.LinkCache, out var head2)) continue;
                            if (!vanillaToHphParts.TryGetValue(head2.ToLinkGetter(), out var part)) continue;
                            raceHeadPartsMale.GetOrAdd(raceFormLinkGetter).Add(head2.ToLinkGetter());
                            changed = true;
                            raceHead.Head.SetTo(part);
                        }
                    }
                }
                if( changed)
                {
                    state.PatchMod.Races.Set(raceOverride);
                }

            }
            // Now NPC records for preset defaults
            // by now you can tell ive given up on efficiency and just wanted to get the damn thing working
            var skippedRaceDefaults = 0;
            foreach(var npcPreset in state.LoadOrder.PriorityOrder.OnlyEnabled().Npc().WinningOverrides())
            {
                try
                {
                    // Some in-game actors also carry the preset flag.
                    var isRacePreset = racePresetKeys.Contains(npcPreset.FormKey)
                        && npcPreset.Configuration.Flags.HasFlag(NpcConfiguration.Flag.IsCharGenFacePreset);

                    // Let the player inherit the updated race defaults.
                    if (!isRacePreset && npcPreset.FormKey != PlayerFormKey
                        && !npcPreset.Race.Equals(Skyrim.Race.FoxRace))
                    {
                        // additional filtering - ra2phoenix
                        // don't need to patch DefaultRace
                        if (npcPreset.Race.Equals(Skyrim.Race.DefaultRace))
                            continue;

                        // don't need npc templates with Traits
                        if (npcPreset.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.Traits))
                            continue;

                        // exit if it does not have the Playable race flag UNLESS: has the FaceGen race flag AND it has a
                        // race morph entry (these are always vanilla races generally so don't need to check what it is)
                        // also don't process (DremoraRace, SnowElfRace, DLC1NordRace, DLC2DremoraRace, DLC2MiraakRace)
                        npcPreset.Race.TryResolve(state.LinkCache, out var npcRace);

                        if(npcRace != null && !npcRace.Flags.HasFlag(Race.Flag.Playable))
                        {
                            if (!npcRace.Flags.HasFlag(Race.Flag.FaceGenHead) || 
                                (npcRace.MorphRace.IsNull
                                ))
                            {
                                continue;
                            }
                        }    

                        if(npcRace == null 
                            || npcRace.Equals(Skyrim.Race.DremoraRace)
                            || npcRace.EditorID == "SnowElfRace"
                            || npcRace.EditorID == "DLC1NordRace"
                            || npcRace.EditorID == "DLC2DremoraRace"
                            || npcRace.EditorID == "DLC2MiraakRace")
                        {
                            continue;
                        }

                        // end additional filtering

                        var raceHeadParts = npcPreset.Configuration.Flags.HasFlag(NpcConfiguration.Flag.Female)
                            ? raceHeadPartsFemale
                            : raceHeadPartsMale;

                        if (!raceHeadParts.TryGetValue(npcPreset.Race, out var currentRaceHeadParts))
                        {
                            continue;
                        }

                        var canPreserveRaceDefaults = true;
                        var npcPartTypes = new HashSet<HeadPart.TypeEnum>();
                        foreach (var part in npcPreset.HeadParts)
                        {
                            if (!part.TryResolve(state.LinkCache, out var headPartGetter))
                            {
                                Console.WriteLine($"Warning: Skipping race-default changes for NPC '{npcPreset.EditorID ?? "<no EditorID>"}' ({npcPreset.FormKey}) because head part {part.FormKey} could not be resolved.");
                                skippedRaceDefaults++;
                                canPreserveRaceDefaults = false;
                                break;
                            }
                            if (headPartGetter.Type is { } type)
                                npcPartTypes.Add(type);
                        }

                        if (canPreserveRaceDefaults)
                        {
                            var changed = false;
                            var npcDeepCopy = npcPreset.DeepCopy();
                            foreach (var part in currentRaceHeadParts)
                            {
                                part.TryResolve(state.LinkCache, out var headPartGetter);
                                if (headPartGetter?.Type == null) continue;
                                if (npcPartTypes.Contains((HeadPart.TypeEnum) headPartGetter.Type)) continue;
                                npcDeepCopy.HeadParts.Add(part);
                                changed = true;
                            }

                            if (changed)
                            {
                                state.PatchMod.Npcs.Set(npcDeepCopy);
                            }
                        }
                    }

                    if (!isRacePreset) continue;
                    for (var index = 0; index < npcPreset.HeadParts.Count; index++)
                    {
                        if (!vanillaToHphParts.TryGetValue(npcPreset.HeadParts[index], out var replacementHead))
                        {
                            continue;
                        }

                        var npcOverride = state.PatchMod.Npcs.GetOrAddAsOverride(npcPreset);
                        npcOverride.HeadParts[index] = replacementHead;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw new InvalidOperationException(
                        $"Failed to patch NPC '{npcPreset.EditorID ?? "<no EditorID>"}' ({npcPreset.FormKey}).", ex);
                }
            }

            if (skippedRaceDefaults > 0)
                Console.WriteLine($"Skipped race-default changes for {skippedRaceDefaults} NPC(s) with unresolved head parts.");
        }
    }
}
