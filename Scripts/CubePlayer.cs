using UnityEngine;

// প্লেয়ার কিউব: কিবোর্ড দিয়ে চলে, দেওয়ালে আটকে যায়,
// অবস্ট্যাকলে লাগলে Lost, ডেস্টিনেশনে ঢুকলে Win.
[RequireComponent(typeof(Rigidbody))]
public class CubePlayer : MonoBehaviour
{
    public float speed = 6f;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    void FixedUpdate()
    {
        var game = PuzzleGame.Instance;
        if (game == null || game.state != PuzzleGame.State.Playing)
        {
            SetVelocity(Vector3.zero);
            return;
        }
        Vector2 m = PuzzleGame.ReadMove();
        SetVelocity(new Vector3(m.x, 0f, m.y) * speed);
    }

    void SetVelocity(Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    void OnCollisionEnter(Collision c)
    {
        if (c.collider.GetComponentInParent<Obstacle>() != null)
            PuzzleGame.Instance.Lose(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Goal>() != null)
            PuzzleGame.Instance.Win();
    }
}
