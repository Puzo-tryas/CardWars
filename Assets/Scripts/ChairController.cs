using System;
using UnityEngine;

public class ChairController : MonoBehaviour
{
    private enum ChairState
    {
        Normal,
        Falling,
        OnFloor
    }

    private ChairState currentState = ChairState.Normal;

    private float currentAngle = 0f;

    private Quaternion startRotation;
    private Quaternion playerStartRotation;

    [SerializeField] private Transform player;
    [SerializeField] private float tiltSpeed = 30f;
    [SerializeField] private int maxQte = 5;
    [SerializeField] private float maxAngle = 25f;
    [SerializeField] private float fallSpeed = 120f;
    private int currentQte;

    private void Start()
    {
        startRotation = transform.localRotation;
        playerStartRotation = player.localRotation;
    }

    private void Update()
    {
        switch (currentState)
        {
            case ChairState.Normal:
                currentQte = 0;

                if (Input.GetKey(KeyCode.S))
                {
                    currentAngle += tiltSpeed * Time.deltaTime;
                }
                else
                {
                    currentAngle -= tiltSpeed * Time.deltaTime;
                }

                currentAngle = Mathf.Clamp(currentAngle, 0f, 35f);

                if(currentAngle > maxAngle)
                {
                    currentState = ChairState.Falling;
                }

                transform.localRotation = startRotation * Quaternion.Euler(-currentAngle, 0f, 0f);

                break;

            case ChairState.Falling:
                currentAngle = Mathf.MoveTowards(currentAngle, 90f, fallSpeed * Time.deltaTime);

                transform.localRotation = startRotation * Quaternion.Euler(-currentAngle, 0f, 0f);

                if(currentAngle >= 90)
                {
                    currentState = ChairState.OnFloor;
                }

                break;

            case ChairState.OnFloor:
                if (Input.GetKeyDown(KeyCode.E))
                {
                currentQte++;
                }

                if(currentQte >= 5)
                {
                    currentAngle = 0;
                    transform.localRotation = startRotation;
                    currentState = ChairState.Normal;
                }

                break;
        }


        if (player != null)
        {
            player.localRotation = playerStartRotation * Quaternion.Euler(-currentAngle, 0f, 0f);
        }
    }
}
