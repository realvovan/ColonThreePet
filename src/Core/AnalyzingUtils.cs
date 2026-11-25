using ColonThreePet.Core.Instances;
using ColonThreePet.Logging;
using System.Text;

namespace ColonThreePet.Core;

public static class AnalyzingUtils {
	public static void PrintAncestryTree(Instance root) {
		StringBuilder sb = new StringBuilder($"{root}:\n");

		void processChildren(Instance root, int indentLevel = 0) {
			root.ForEachChild(c => {
				sb.AppendLine($"{new string(' ', indentLevel * 4)}{c}");
				processChildren(c, indentLevel + 1);
			});
		}

		processChildren(root);

		Logger.Debug(sb.ToString());
	}
}