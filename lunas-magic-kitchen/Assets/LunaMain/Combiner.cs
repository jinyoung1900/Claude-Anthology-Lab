using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RecipeItem
{
    public string ingredientA;
    public string ingredientB;
    public GameObject resultObject;
    public string resultWordName;
    public AudioClip clipKo;
    public AudioClip clipFi;
    public AudioClip clipEn;
    [Tooltip("Comma-separated ingredient ids that are not used up, e.g. \"fire,water\". They stay or float back home.")]
    public string keepIngredients;
    [Tooltip("Optional: where the result appears (e.g. next to the water glass). Empty = where the ingredients met.")]
    public Transform resultSpawnPoint;
}

public class Combiner : MonoBehaviour
{
    public static Combiner Instance { get; private set; }

    [SerializeField] private List<RecipeItem> recipes = new List<RecipeItem>();
    [SerializeField] private ParticleSystem combineSparkle;
    [SerializeField] private AudioSource combineAudio;
    [SerializeField] private float combineCooldown = 1f;
    [SerializeField] private float respawnDelay = 1.5f;

    public static event System.Action<RecipeItem> OnRecipeDiscovered;
    private float lastCombineTime = -10f;

    private void Awake()
    {
        Instance = this;
    }

    public bool HasRecipe(string idA, string idB)
    {
        if (string.IsNullOrEmpty(idA) || string.IsNullOrEmpty(idB)) return false;
        idA = idA.ToLower(); idB = idB.ToLower();
        foreach (var recipe in recipes)
        {
            string reqA = recipe.ingredientA.ToLower(), reqB = recipe.ingredientB.ToLower();
            if ((idA == reqA && idB == reqB) || (idA == reqB && idB == reqA)) return true;
        }
        return false;
    }

    public bool TryCombine(GrabbableWord itemA, GrabbableWord itemB)
    {
        if (itemA == null || itemB == null) return false;
        if (!itemA.gameObject.activeInHierarchy || !itemB.gameObject.activeInHierarchy) return false;
        if (Time.time - lastCombineTime < combineCooldown) return false;

        string idA = itemA.wordId.ToLower();
        string idB = itemB.wordId.ToLower();

        foreach (var recipe in recipes)
        {
            string reqA = recipe.ingredientA.ToLower();
            string reqB = recipe.ingredientB.ToLower();

            if ((idA == reqA && idB == reqB) || (idA == reqB && idB == reqA))
            {
                lastCombineTime = Time.time;
                ExecuteRecipe(recipe, itemA, itemB);
                return true;
            }
        }

        return false;
    }

    private void ExecuteRecipe(RecipeItem recipe, GrabbableWord itemA, GrabbableWord itemB)
    {
        Debug.Log($"[Combiner] Recipe matched! {itemA.wordId} + {itemB.wordId} = {recipe.resultWordName}");

        Vector3 mixPos = (itemA.transform.position + itemB.transform.position) * 0.5f;
        Vector3 spawnPos = recipe.resultSpawnPoint != null ? recipe.resultSpawnPoint.position : mixPos;
        if (recipe.resultSpawnPoint == null && Camera.main != null)
        {
            // pop the result out a little towards the player so it never sits inside the kept ingredient
            Vector3 toCam = Camera.main.transform.position - mixPos; toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.01f) spawnPos += toCam.normalized * 0.22f;
            spawnPos += Vector3.up * 0.08f;
        }

        // Hide ingredients (kept ones stay / float back home)
        HandleIngredient(itemA, recipe);
        HandleIngredient(itemB, recipe);

        // Show result object (re-enabled so its OnEnable effects replay)
        if (recipe.resultObject != null)
        {
            GrabbableWord heldResult = recipe.resultObject.GetComponent<GrabbableWord>();
            if (heldResult != null && GrabbableWord.CurrentlyHeld == heldResult) heldResult.Drop();
            recipe.resultObject.SetActive(false);
            recipe.resultObject.transform.position = spawnPos;
            recipe.resultObject.SetActive(true);
        }

        if (combineSparkle != null)
        {
            combineSparkle.transform.position = mixPos;
            combineSparkle.Play();
            if (recipe.resultSpawnPoint != null)
            {
                ParticleSystem extra = Instantiate(combineSparkle, spawnPos, Quaternion.identity);
                extra.Play();
                Destroy(extra.gameObject, 2f);
            }
        }

        if (combineAudio != null) combineAudio.Play();

        // Speak result in Korean -> Finnish -> English
        if (WordSpeaker.Instance != null && !string.IsNullOrEmpty(recipe.resultWordName))
        {
            WordSpeaker.Instance.SpeakWord(recipe.resultWordName, recipe.clipKo, recipe.clipFi, recipe.clipEn);
        }

        if (LunaGuide.Instance != null) LunaGuide.Instance.Praise();
        OnRecipeDiscovered?.Invoke(recipe);
    }

    private void HandleIngredient(GrabbableWord item, RecipeItem recipe)
    {
        if (IsKept(item.wordId, recipe))
        {
            if (GrabbableWord.CurrentlyHeld == item) item.Drop();
            item.ReturnToSpawn();
        }
        else
        {
            if (GrabbableWord.CurrentlyHeld == item) item.Drop();
            item.gameObject.SetActive(false);
            if (item.respawnWhenUsed) StartCoroutine(RespawnLater(item));
        }
    }

    // Used-up ingredients (egg, apple...) pop back in at their start position.
    private System.Collections.IEnumerator RespawnLater(GrabbableWord item)
    {
        yield return new WaitForSeconds(respawnDelay);
        if (item == null) yield break;
        item.ResetToSpawn();
        Vector3 scale = item.transform.localScale;
        item.transform.localScale = scale * 0.01f;
        item.gameObject.SetActive(true);
        if (combineSparkle != null)
        {
            ParticleSystem p = Instantiate(combineSparkle, item.transform.position, Quaternion.identity);
            p.Play();
            Destroy(p.gameObject, 2f);
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            item.transform.localScale = scale * Mathf.SmoothStep(0.01f, 1f, t);
            yield return null;
        }
        item.transform.localScale = scale;
    }

    private static bool IsKept(string id, RecipeItem recipe)
    {
        if (string.IsNullOrEmpty(recipe.keepIngredients)) return false;
        foreach (string s in recipe.keepIngredients.Split(','))
            if (s.Trim().Equals(id, System.StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
