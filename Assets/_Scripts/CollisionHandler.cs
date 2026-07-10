using UnityEngine;

public class CollisionHandler : MonoBehaviour
{
    private RocketController rocket;

    private void Start()
    {
        rocket = GetComponent<RocketController>();
        if (rocket == null)
        {
            rocket = GetComponentInParent<RocketController>();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (rocket == null || rocket.currentState != RocketController.RocketState.Launching)
            return;

        // 1. Check if it's a WeakSpot
        if (other.TryGetComponent<WeakSpot>(out WeakSpot weakSpot))
        {
            Wall wall = other.GetComponentInParent<Wall>();
            if (wall != null)
            {
                bool hitRegistered = wall.RegisterHit(transform.position.x, rocket.IsFeverMode());
                if (hitRegistered)
                {
                    rocket.OnHitWeakSpot();
                }
            }
        }
        // 2. Check if it's a PowerUp
        else if (other.TryGetComponent<PowerUpItem>(out PowerUpItem powerUp))
        {
            powerUp.Collect();
            rocket.ReturnToBottom();
        }
        // 3. Check if it is a Wall (on itself or in parent)
        else if (other.TryGetComponent<Wall>(out Wall wall) || other.GetComponentInParent<Wall>() != null)
        {
            if (wall == null) wall = other.GetComponentInParent<Wall>();

            if (wall != null)
            {
                if (rocket.IsFeverMode() || (rocket.IsPiercing() && rocket.HasPiercedFirstWall()))
                {
                    // Fever mode or activated Piercing pierces through anything
                    wall.RegisterHit(transform.position.x, true);
                    rocket.OnHitWeakSpot(); // Acts like a success, continues or returns depending on pierce
                }
                else if (wall.IsDecoy)
                {
                    // Decoy hit triggers immediate damage/reset
                    wall.RegisterHit(transform.position.x, false);
                    rocket.ResetRocket();
                }
                else if (wall.HasWeakSpot() && wall.IsHitInWeakSpotRange(transform.position.x))
                {
                    // Rocket hit the wall trigger but is aligned with the weak spot's X range!
                    // Treat it as a weak spot hit.
                    bool hitRegistered = wall.RegisterHit(transform.position.x, false);
                    if (hitRegistered)
                    {
                        rocket.OnHitWeakSpot();
                    }
                }
                else
                {
                    // Normal wall hard part hit
                    rocket.OnHitWallHardPart();
                }
            }
        }
    }
}
