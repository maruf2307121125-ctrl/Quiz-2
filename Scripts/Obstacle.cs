using UnityEngine;

// অবস্ট্যাকল: সবসময় ঘুরতেই থাকে।
//  - radius > 0 হলে একটা কেন্দ্রের চারপাশে বৃত্তাকারে ঘোরে
//  - spin দিয়ে নিজের X, Y, Z অক্ষে ঘোরে (চারদিকে রোটেট)
public class Obstacle : MonoBehaviour
{
    public Vector3 center;
    public float radius = 0f;
    public float orbitSpeed = 0f;   // ডিগ্রি/সেকেন্ড
    public float angle;
    public Vector3 spin;            // ডিগ্রি/সেকেন্ড (X, Y, Z)
    Rigidbody rb;

    void Awake() { rb = GetComponent<Rigidbody>(); }

    Vector3 OrbitPosition()
    {
        float a = angle * Mathf.Deg2Rad;
        return center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
    }

    void FixedUpdate()
    {
        angle += orbitSpeed * Time.fixedDeltaTime;
        Vector3 pos = OrbitPosition();
        Quaternion rot = transform.rotation * Quaternion.Euler(spin * Time.fixedDeltaTime);

        if (rb != null) { rb.MovePosition(pos); rb.MoveRotation(rot); }
        else transform.SetPositionAndRotation(pos, rot);
    }
}
