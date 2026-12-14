using TMPro;
using UnityEngine;

// RECIPE BOARD: shows every combination; each discovery is revealed and lit up.
public class LunaRecipeBoard : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public string result;
        [TextArea] public string hiddenText;
        [TextArea] public string revealedText;
        public TextMeshPro text;
        public Renderer highlight;
        [HideInInspector] public bool found;
    }

    public Row[] rows;

    void OnEnable() { Combiner.OnRecipeDiscovered += Handle; }
    void OnDisable() { Combiner.OnRecipeDiscovered -= Handle; }

    void Start()
    {
        if (rows == null) return;
        foreach (var r in rows)
        {
            if (r.text) r.text.text = r.hiddenText;
            if (r.highlight) r.highlight.enabled = false;
        }
    }

    void Handle(RecipeItem recipe)
    {
        if (rows == null || recipe == null) return;
        foreach (var r in rows)
        {
            if (!string.Equals(r.result, recipe.resultWordName, System.StringComparison.OrdinalIgnoreCase)) continue;
            r.found = true;
            if (r.text) r.text.text = r.revealedText;
            if (r.highlight) r.highlight.enabled = true;
        }
    }
}
