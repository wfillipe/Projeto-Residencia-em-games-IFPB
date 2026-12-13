using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class SceneExit : MonoBehaviour
{
    [SerializeField] private string destinationScene;
    [SerializeField] private string upgradedDestinationScene;
    [SerializeField, Range(2, 3)] private int minimumUpgradeLevel = 2;
    [SerializeField] private string maxLevelDestinationScene;
    [SerializeField] private SceneFade fade;

    [SerializeField] private string markerLabel;

    private TextMesh marker;
    private Transform player;

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;

        // A placa acompanha a posição do gatilho configurado na cena.
        var sign = new GameObject("Placa da saída");
        sign.transform.SetParent(transform, false);
        sign.transform.localPosition = new Vector3(0f, 1.2f, -0.05f);
        marker = sign.AddComponent<TextMesh>();
        marker.anchor = TextAnchor.MiddleCenter;
        marker.alignment = TextAlignment.Center;
        marker.fontSize = 48;
        marker.characterSize = 0.085f;
        marker.color = new Color(1f, 0.85f, 0.52f);
        var markerRenderer = sign.GetComponent<MeshRenderer>();
        markerRenderer.sortingLayerName = "Foreground";
        markerRenderer.sortingOrder = 100;
        sign.SetActive(false);
    }

    private void Update()
    {
        if (marker == null || player == null)
            return;

        bool near = ((Vector2)(player.position - transform.position)).sqrMagnitude < 25f;
        marker.gameObject.SetActive(near);
        if (near)
        {
            string destination = CurrentDestination();
            marker.text = !string.IsNullOrEmpty(markerLabel) ? markerLabel :
                destination == maxLevelDestinationScene ? "Arena" :
                destination == upgradedDestinationScene ? "Caverna profunda" :
                destination.EndsWith("Primeira cena.unity") ? "Voltar à forja" : "Entrada da caverna";
        }
    }

    private void OnTriggerEnter2D(Collider2D other) => TryExit(other);

    private void OnTriggerStay2D(Collider2D other) => TryExit(other);

    private void TryExit(Collider2D other)
    {
        if (SceneFade.Busy || fade == null)
            return;

        Rigidbody2D body = other.attachedRigidbody;
        if (body != null && body.CompareTag("Player") &&
            body.TryGetComponent<Health>(out var health) && health.IsAlive)
            fade.GoTo(CurrentDestination());
    }

    private string CurrentDestination()
    {
        int level = OreInventory.PickaxeLevel;
        if (level == 3 && !string.IsNullOrEmpty(maxLevelDestinationScene))
            return maxLevelDestinationScene;

        return level >= minimumUpgradeLevel && !string.IsNullOrEmpty(upgradedDestinationScene)
            ? upgradedDestinationScene
            : destinationScene;
    }
}
