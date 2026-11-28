using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class SJ_InfiniteFloor2D : MonoBehaviour
{
    // 00 - REFERENCES
    // Uses a Square sprite and BoxCollider2D as one continuous test floor.
    // Utilise un sprite carré et un BoxCollider2D comme sol de test continu.
    [Header("00 | References / Références")]
    public Transform slime;

    // 01 - INFINITE FLOOR
    // Extends the floor to the right before the slime can reach its edge.
    // Allonge le sol vers la droite avant que le slime n'atteigne son bord.
    [Header("01 | Infinite Floor / Sol infini")]
    [Min(1f)] public float extendWhenWithin = 35f;
    [Min(1f)] public float extensionLength = 100f;

    private BoxCollider2D floorCollider;

    private void Awake()
    {
        floorCollider = GetComponent<BoxCollider2D>();
    }

    // 02 - EXTEND FLOOR
    // Grows the existing floor without creating new physics objects.
    // Agrandit le sol existant sans créer de nouveaux objets physiques.
    private void LateUpdate()
    {
        if (slime == null) return;

        Bounds bounds = floorCollider.bounds;
        float requiredRightEdge = slime.position.x + extendWhenWithin;
        if (requiredRightEdge <= bounds.max.x || bounds.size.x <= 0f) return;

        // Add enough length to cover the slime plus the next stretch.
        // Ajoute assez de longueur pour couvrir le slime et la suite du parcours.
        float addedWidth = (requiredRightEdge - bounds.max.x) + extensionLength;
        float newWidth = bounds.size.x + addedWidth;
        float scaleFactor = newWidth / bounds.size.x;

        // Keep the left edge fixed: increase width, then move the center right.
        // Garde le bord gauche fixe : augmente la largeur puis décale le centre à droite.
        Vector3 scale = transform.localScale;
        scale.x *= scaleFactor;
        transform.localScale = scale;
        transform.position += Vector3.right * (addedWidth * 0.5f);
    }
}
