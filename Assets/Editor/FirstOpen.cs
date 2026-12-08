using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>
    /// Erstes Öffnen nach dem Klonen: Hauptszene und Abschnitte liegen nicht im Repository (sie sind groß und in einer Minute neu gebaut).
    /// Fehlen sie, bietet der Editor an, sie zu erzeugen – danach öffnet er die Hauptszene.
    /// </summary>
    [InitializeOnLoad]
    public static class FirstOpen
    {
        const string AskedKey = "Y2555.Erststart.Gefragt";

        static FirstOpen()
        {
            // Im Batchmode entscheidet der Aufruf selbst, was gebaut wird (BuildForge erzeugt die Welt bei Bedarf).
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += Check;
        }

        static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (Pipeline.WorldReady) return;
            // nur einmal je Editor-Sitzung fragen; über das Menü „Y2555 → Welt erzeugen“ geht es jederzeit
            if (SessionState.GetBool(AskedKey, false)) return;
            SessionState.SetBool(AskedKey, true);
            bool build = EditorUtility.DisplayDialog("THE YEAR 2555",
                "Die Welt ist auf diesem Rechner noch nicht erzeugt: Hauptszene und Abschnitte liegen nicht im Repository.\n\nJetzt bauen? Das dauert ein bis drei Minuten.",
                "Welt erzeugen", "Später");
            if (!build) return;
            Pipeline.Bootstrap();
            if (Pipeline.WorldReady) EditorSceneManager.OpenScene(WorldForge.ScenePath, OpenSceneMode.Single);
        }
    }
}
