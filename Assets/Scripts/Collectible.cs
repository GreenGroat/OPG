using UnityEngine;

public class Collectible : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int scoreValue = 1;
    [SerializeField] private float rotateSpeed = 180f;

    private void Update()
    {
        transform.Rotate(0, rotateSpeed * Time.deltaTime, 0);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            UIManager ui = FindObjectOfType<UIManager>();
            if (ui != null)
                ui.AddScore(scoreValue);

            Destroy(gameObject);
        }
    }
}