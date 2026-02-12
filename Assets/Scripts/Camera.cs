using UnityEngine;
using System.Collections;

public class MouseLook : MonoBehaviour
{
    public float mouseSensitivity = 2.0f;
    private float rotationX = 0.0f;

    void Update()
    {
        rotationX -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        rotationX = Mathf.Clamp(rotationX, -90f, 90f);
        transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
    }
}