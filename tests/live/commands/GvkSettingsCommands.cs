using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.Utils;

namespace SETestKit
{
	/// <summary>
	/// GVK_Settings' own setk do commands, read from the game's loaded definitions (hub #834). A command that finds a
	/// problem throws, and its message is what setk prints. Compiled into the mod only while it is tested.
	/// </summary>
	[MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
	public class GvkSettingsCommands : ModCommands
	{
		readonly Dictionary<string, bool> originalLos = new Dictionary<string, bool>();

		protected override void Register()
		{
			Adds<IMyTerminalBlock>("asmspeed", "an assembler's AssemblySpeed from its definition",
				block => ((MyAssemblerDefinition)Def(block)).AssemblySpeed);
			Adds<IMyTerminalBlock>("raycastlimit", "a camera block's own RaycastDistanceLimit, as a script reads it",
				block => ((Sandbox.ModAPI.Ingame.IMyCameraBlock)block).RaycastDistanceLimit);
			Adds<IMyTerminalBlock>("author", "who built the block (its author, not its owner): player, nobody or an identity id",
				block => Author(((IMyCubeBlock)block).SlimBlock.BuiltBy));
			Adds<IMyTerminalBlock>("comps", "a block definition's components as Item xCount, in build order",
				block => Components(Def(block)));

			On("antennas-los", "antennas-los", "fails if a laser antenna definition still requires line of sight", words =>
			{
				var all = MyDefinitionManager.Static.GetAllDefinitions().OfType<MyLaserAntennaDefinition>().ToList();
				if (all.Count == 0)
					throw new Exception("no laser antenna definitions loaded");
				var bad = all.Where(d => d.RequireLineOfSight).Select(d => d.Id.SubtypeName).ToList();
				if (bad.Count > 0)
					throw new Exception("laser antennas that require line of sight: " + string.Join(", ", bad));
				return all.Count + " laser antenna definitions, none require line of sight";
			});

			On("cameras-capped", "cameras-capped", "fails if a camera definition is still unlimited or reaches past 15 km (hub #774)", words =>
			{
				var all = MyDefinitionManager.Static.GetAllDefinitions().OfType<MyCameraBlockDefinition>().ToList();
				if (all.Count == 0)
					throw new Exception("no camera definitions loaded");
				var bad = all.Where(d => d.RaycastDistanceLimit < 0 || d.RaycastDistanceLimit > 15000)
					.Select(d => d.Id.SubtypeName + " " + d.RaycastDistanceLimit).ToList();
				if (bad.Count > 0)
					throw new Exception("cameras not capped at 15 km: " + string.Join(", ", bad));
				return all.Count + " camera definitions, all capped at 15 km or less";
			});

			On("set-los", "set-los <true|false|reset>", "sets RequireLineOfSight on every laser antenna definition (reset: back to what the mod set); blocks built later read it", words =>
			{
				foreach (var def in MyDefinitionManager.Static.GetAllDefinitions().OfType<MyLaserAntennaDefinition>())
				{
					bool original;
					if (!originalLos.TryGetValue(def.Id.SubtypeName, out original))
						originalLos[def.Id.SubtypeName] = original = def.RequireLineOfSight;
					def.RequireLineOfSight = words[0] == "reset" ? original : bool.Parse(words[0]);
				}
				return null;
			});

			On("groups","groups [filter]", "lists block variant groups and their blocks", words =>
			{
				var text = new StringBuilder();
				foreach (var g in MyDefinitionManager.Static.GetBlockVariantGroupDefinitions().OrderBy(x => x.Key))
				{
					var name = g.Key;
					if (words.Count > 0 && name.IndexOf(words[0], StringComparison.OrdinalIgnoreCase) < 0)
						continue;
					text.AppendLine(name + ": " + string.Join(" ", g.Value.Blocks.Select(b => b.Id.SubtypeName)));
				}
				return text.ToString();
			});

			On("group-has", "group-has <group> <subtype>...", "fails unless the group lists every subtype, each defined and public", words =>
			{
				var group = Group(words[0]);
				var listed = group.Blocks.ToDictionary(b => b.Id.SubtypeName, b => b);
				var missing = new List<string>();
				var hidden = new List<string>();
				foreach (var sub in words.Skip(1))
				{
					MyCubeBlockDefinition def;
					if (!listed.TryGetValue(sub, out def)) { missing.Add(sub); continue; }
					if (!def.Public) hidden.Add(sub);
				}
				if (missing.Count > 0)
					throw new Exception(words[0] + " lacks: " + string.Join(", ", missing));
				if (hidden.Count > 0)
					throw new Exception(words[0] + " has them but not public: " + string.Join(", ", hidden));
				return words[0] + " lists all " + (words.Count - 1) + " (" + group.Blocks.Length + " blocks in the group)";
			});

			On("mod-file","mod-file <path in the mod>...", "fails unless every file exists in the mod", words =>
			{
				var missing = words.Where(w => !MyAPIGateway.Utilities.FileExistsInModLocation(w, ModContext.ModItem)).ToList();
				if (missing.Count > 0)
					throw new Exception("not in the mod: " + string.Join(", ", missing));
				return words.Count + " files exist";
			});

			On("mod-file-lacks", "mod-file-lacks <path in the mod> <text>...", "fails if the file contains any listed substring", words =>
			{
				string text;
				using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation(words[0], ModContext.ModItem))
					text = reader.ReadToEnd();
				var found = words.Skip(1).Where(s => text.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
				if (found.Count > 0)
					throw new Exception(words[0] + " still mentions: " + string.Join(", ", found));
				return words[0] + " lacks all " + (words.Count - 1);
			});

			On("deconstruct-id", "deconstruct-id <blockSubtype> <componentSubtype> <Type/Subtype>", "fails unless the block's component deconstructs into Type/Subtype", words =>
			{
				var def = Block(words[0]);
				var comp = def.Components.FirstOrDefault(c => c.Definition != null && c.Definition.Id.SubtypeName == words[1]);
				if (comp == null)
					throw new Exception(words[0] + " has no component " + words[1]);
				string got = comp.DeconstructItem == null ? "<null>" :
					comp.DeconstructItem.Id.TypeId.ToString().Replace("MyObjectBuilder_", "") + "/" + comp.DeconstructItem.Id.SubtypeName;
				if (!string.Equals(got, words[2], StringComparison.Ordinal))
					throw new Exception(words[0] + " " + words[1] + " deconstructs to " + got + " (want " + words[2] + ")");
				return words[0] + " " + words[1] + " -> " + got;
			});

			On("def-cost", "def-cost <subtype>","a cube block definition's components", words => Components(Block(words[0])));

			// setk's def: reads cannot see these fields.
			On("hidden-tool", "hidden-tool <subtype> <radius> [offset]", "fails unless the welder or grinder has this sensor radius (and offset) and is hidden", words =>
			{
				var def = (MyShipToolDefinition)Block(words[0]);
				var got = "radius " + def.SensorRadius + ", offset " + def.SensorOffset + ", Public " + def.Public + ", GuiVisible " + def.GuiVisible;
				if (def.Public || def.GuiVisible || Differs(def.SensorRadius, words[1]) || (words.Count > 2 && Differs(def.SensorOffset, words[2])))
					throw new Exception(words[0] + ": " + got);
				return words[0] + " ok: " + got;
			});

			On("same-cost", "same-cost <a> <b>", "fails unless both definitions have the same components", words =>
			{
				var a = Components(Block(words[0]));
				var b = Components(Block(words[1]));
				if (Sorted(Block(words[0])) != Sorted(Block(words[1])))
					throw new Exception(words[0] + " [" + a + "] differs from " + words[1] + " [" + b + "]");
				return words[0] + " = " + words[1] + " [" + a + "]";
			});

			On("xml-cost", "xml-cost <file in the mod, e.g. Data/ModAdjuster/CubeBlocks/CubeBlocks_Control.xml> <subtype>",
				"the components a ModAdjuster file gives a block (the engine does not run ModAdjusterV2)", words => FileComponents(words[0], words[1]));

			On("xml-same-cost", "xml-same-cost <file> <subtype in the file> <subtype in the game>", "fails unless the file's components equal the game definition's", words =>
			{
				var fromFile = FileComponents(words[0], words[1]);
				var inGame = Sorted(Block(words[2]));
				if (fromFile != inGame)
					throw new Exception(words[1] + " in the file [" + fromFile + "] differs from " + words[2] + " in the game [" + inGame + "]");
				return words[1] + " = " + words[2] + " [" + inGame + "]";
			});

			On("xml-cheaper", "xml-cheaper <file> <subtype in the file> <subtype in the game>", "fails unless the file's block has fewer components than the game's", words =>
			{
				int fromFile = FileComponents(words[0], words[1]).Split(',').Sum(c => int.Parse(c.Substring(c.LastIndexOf('x') + 1)));
				int inGame = Block(words[2]).Components.Sum(c => c.Count);
				if (fromFile >= inGame)
					throw new Exception(words[1] + " has " + fromFile + " components, " + words[2] + " has " + inGame);
				return words[1] + " " + fromFile + " < " + words[2] + " " + inGame;
			});

			On("cheaper","cheaper <a> <b>", "fails unless a has fewer total components than b", words =>
			{
				var a = Block(words[0]);
				var b = Block(words[1]);
				int na = a.Components.Sum(c => c.Count), nb = b.Components.Sum(c => c.Count);
				if (na >= nb)
					throw new Exception(words[0] + " has " + na + " components, " + words[1] + " has " + nb);
				return words[0] + " " + na + " < " + words[1] + " " + nb;
			});

			On("br-rule", "br-rule <Type/Subtype> <Field=Value>...", "fails unless BlockRestrictions_GVK.sbc has a DefaultSetting for Type/Subtype with every Field=Value", words =>
			{
				var rules = ReadBlockRestrictions();
				Dictionary<string, string> rule;
				if (!rules.TryGetValue(words[0], out rule))
					throw new Exception("BlockRestrictions_GVK.sbc has no DefaultSetting for " + words[0]);
				var bad = new List<string>();
				foreach (var pair in words.Skip(1))
				{
					int eq = pair.IndexOf('=');
					if (eq < 1) throw new Exception("expected Field=Value, got " + pair);
					string key = pair.Substring(0, eq), want = pair.Substring(eq + 1);
					string got;
					if (!rule.TryGetValue(key, out got) || !string.Equals(got, want, StringComparison.OrdinalIgnoreCase))
						bad.Add(key + "=" + (got ?? "<missing>") + " (want " + want + ")");
				}
				if (bad.Count > 0)
					throw new Exception(words[0] + ": " + string.Join(", ", bad));
				return words[0] + " ok";
			});

			On("br-absent", "br-absent <Type/Subtype>...", "fails if BlockRestrictions_GVK.sbc still has a DefaultSetting for any listed Type/Subtype", words =>
			{
				var rules = ReadBlockRestrictions();
				var present = words.Where(w => rules.ContainsKey(w)).ToList();
				if (present.Count > 0)
					throw new Exception("BlockRestrictions_GVK.sbc still defines: " + string.Join(", ", present));
				return words.Count + " types absent";
			});

			On("def-desc", "def-desc <subtype> <text>...", "fails unless the block definition's DescriptionText contains every text snippet", words =>
			{
				var def = Block(words[0]);
				string desc = def.DescriptionText ?? "";
				var missing = words.Skip(1).Where(s => desc.IndexOf(s, StringComparison.OrdinalIgnoreCase) < 0).ToList();
				if (missing.Count > 0)
					throw new Exception(words[0] + " description lacks: " + string.Join(", ", missing) + " (was: " + desc + ")");
				return words[0] + " description ok";
			});

			// Splits every block at X >= minX off a grid into a named second grid so scenarios can test both halves (J8).
			On("split-half", "split-half <grid> <minX> <newName>", "splits all blocks with X >= minX off grid and names the new grid newName", words =>
			{
				IMyCubeGrid target = null;
				MyAPIGateway.Entities.GetEntities(null, e =>
				{
					var g = e as IMyCubeGrid;
					if (g != null && g.CustomName == words[0]) target = g;
					return false;
				});
				if (target == null) throw new Exception("no grid named " + words[0]);
				int minX = int.Parse(words[1]);
				var all = new List<IMySlimBlock>();
				target.GetBlocks(all);
				var right = all.Where(b => b.Position.X >= minX).ToList();
				if (right.Count == 0) throw new Exception(words[0] + " has no blocks with X >= " + minX);
				var created = target.Split(right, true);
				if (created == null) throw new Exception("splitting " + words[0] + " returned null");
				created.CustomName = words[2];
				return words[0] + " split into " + words[2] + " (" + right.Count + " blocks)";
			});
		}

		static bool Differs(float value, string want)
		{
			return Math.Abs(value - float.Parse(want, System.Globalization.CultureInfo.InvariantCulture)) > 0.001f;
		}

		static string Author(long id)
		{
			var player = MyAPIGateway.Session.LocalHumanPlayer;
			return id == 0 ? "nobody" : player != null && id == player.IdentityId ? "player" : id.ToString();
		}

		static MyCubeBlockDefinition Def(IMyTerminalBlock block)
		{
			return (MyCubeBlockDefinition)((IMyCubeBlock)block).SlimBlock.BlockDefinition;
		}

		static MyCubeBlockDefinition Block(string subtype)
		{
			var def = MyDefinitionManager.Static.GetAllDefinitions().OfType<MyCubeBlockDefinition>()
				.FirstOrDefault(d => d.Id.SubtypeName == subtype);
			if (def == null)
				throw new Exception("no block definition with subtype " + subtype);
			return def;
		}

		static MyBlockVariantGroup Group(string subtype)
		{
			MyBlockVariantGroup group;
			if (MyDefinitionManager.Static.GetBlockVariantGroupDefinitions().TryGetValue(subtype, out group))
				return group;
			throw new Exception("no block variant group " + subtype);
		}

		static string Components(MyCubeBlockDefinition def)
		{
			return string.Join(", ", def.Components.Select(c => c.Definition.Id.SubtypeName + " x" + c.Count));
		}

		/// <summary>
		/// Reads a ModAdjuster file shipped in the mod and returns the Components of one definition, items added up and
		/// sorted like Sorted. Plain text scanning: the whitelist has no XML reader.
		/// </summary>
		string FileComponents(string file, string subtype)
		{
			string text;
			using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation(file, ModContext.ModItem))
				text = reader.ReadToEnd();
			int at = text.IndexOf("<SubtypeId>" + subtype + "</SubtypeId>", StringComparison.Ordinal);
			if (at < 0)
				throw new Exception(file + " has no definition for " + subtype);
			int from = text.IndexOf("<Components>", at, StringComparison.Ordinal);
			int to = text.IndexOf("</Components>", at, StringComparison.Ordinal);
			if (from < 0 || to < from)
				throw new Exception(subtype + " in " + file + " has no Components");
			int next = text.IndexOf("</Definition>", at, StringComparison.Ordinal);
			if (next >= 0 && next < from)
				throw new Exception(subtype + " in " + file + " has no Components");
			var totals = new SortedDictionary<string, int>();
			int pos = from;
			while (true)
			{
				pos = text.IndexOf("<Component Subtype=\"", pos, StringComparison.Ordinal);
				if (pos < 0 || pos > to)
					break;
				pos += "<Component Subtype=\"".Length;
				string item = text.Substring(pos, text.IndexOf('"', pos) - pos);
				int countAt = text.IndexOf("Count=\"", pos, StringComparison.Ordinal) + "Count=\"".Length;
				int count = int.Parse(text.Substring(countAt, text.IndexOf('"', countAt) - countAt));
				int sum;
				totals.TryGetValue(item, out sum);
				totals[item] = sum + count;
			}
			return string.Join(", ", totals.Select(t => t.Key + " x" + t.Value));
		}

		/// <summary>The components with equal items added up, so the order of two lists does not matter.</summary>
		static string Sorted(MyCubeBlockDefinition def)
		{
			return string.Join(", ", def.Components.GroupBy(c => c.Definition.Id.SubtypeName)
				.OrderBy(g => g.Key).Select(g => g.Key + " x" + g.Sum(c => c.Count)));
		}

		// Parses [DefaultSetting] blocks from BlockRestrictions_GVK.sbc (plain text: whitelist has no XML reader).
		Dictionary<string, Dictionary<string, string>> ReadBlockRestrictions()
		{
			string text;
			using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation("Data/BlockRestrictions_GVK.sbc", ModContext.ModItem))
				text = reader.ReadToEnd();
			var rules = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
			int pos = 0;
			while (true)
			{
				int start = text.IndexOf("[DefaultSetting]", pos, StringComparison.Ordinal);
				if (start < 0) break;
				int end = text.IndexOf("[/DefaultSetting]", start, StringComparison.Ordinal);
				if (end < 0) break;
				string block = text.Substring(start, end - start);
				var fields = new Dictionary<string, string>(StringComparer.Ordinal);
				int f = 0;
				while (f < block.Length)
				{
					int lb = block.IndexOf('[', f);
					if (lb < 0) break;
					int rb = block.IndexOf(']', lb + 1);
					if (rb < 0) break;
					string tag = block.Substring(lb + 1, rb - lb - 1);
					if (tag.StartsWith("/", StringComparison.Ordinal) || tag == "DefaultSetting")
					{
						f = rb + 1;
						continue;
					}
					string close = "[/" + tag + "]";
					int c = block.IndexOf(close, rb + 1, StringComparison.Ordinal);
					if (c < 0) { f = rb + 1; continue; }
					fields[tag] = block.Substring(rb + 1, c - rb - 1).Trim();
					f = c + close.Length;
				}
				string type;
				if (fields.TryGetValue("Type", out type))
					rules[type] = fields;
				pos = end + "[/DefaultSetting]".Length;
			}
			return rules;
		}
	}
}
