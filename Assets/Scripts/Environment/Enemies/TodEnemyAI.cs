using System.Collections;
using UnityEngine;

public class TodEnemyAI : EnemyBase
{
    private bool launching;
    private bool hasHitPlayer;
    private float launchCooldown = 1f;
    private float curLaunchCooldown;

    //Add to USB
    [SerializeField]
    private TrailRenderer launchTrail;

    [SerializeField]
    private GameObject[] leftWheels;

    [SerializeField]
    private GameObject[] rightWheels;

    /// <summary>
    /// Stored rotation from previous fixed frame
    /// </summary>
    private Vector3 oldRotation;

    /// <summary>
    /// Reduction of speed when turning
    /// </summary>
    [SerializeField]
    private float turnReduction = 5;
    /// <summary>
    /// Turn speed handler
    /// </summary>
    private float nextToSpeed = 0;

    [SerializeField]
    private Animator animator;

    public override void Start()
    {
        base.Start();
        DisableTrail();
    }


    public override void Movement()
    {
        MoveToTarget(GetTarget().transform.position, GetAttackingStatus() ? movementSpeed / 16 : movementSpeed); // Move to target
    }

    public override void UnalertedMovement()
    {
        if (Vector3.Distance(transform.position, GetStartingPosition()) > 2)
        {
            MoveToTarget(GetStartingPosition(), GetAttackingStatus() ? movementSpeed / 16 : movementSpeed); // Move back to start position
        }
        else
        {
            RotateWheels(0, 0);
        }
        return;

    }

    public override bool CheckAttackViability()
    {
        curAttackCooldown -= Time.fixedDeltaTime;

        // Check if target within attacking distance
        if (Vector3.Distance(transform.position, GetTarget().transform.position) > attackRange)
        {
            return false;
        }

        // Calculate angle between object forward and target
        Vector3 direction = GetTarget().transform.position - transform.position;
        Quaternion toRotation = Quaternion.FromToRotation(transform.forward, direction);
        if (toRotation.y > attackConeRadius || toRotation.y < -attackConeRadius)
        {
            return false;
        }

        // Check attack cooldown
        if (curAttackCooldown > 0)
        {
            return false;
        }

        // Check if already attacking
        if (GetAttackingStatus())
        {
            return false;
        }

        if (launching || curLaunchCooldown > 0)
        {
            return false;
        }



        // Return true if all checks weren't triggered
        return true;

    }

    public override void Attack()
    {
        hasHitPlayer = false;
        launching = true;
        print("launching: " + launching);
        launchTrail.enabled = true;

        base.Attack();

        KnockbackAI(Vector3.zero, 1, ForceMode.VelocityChange, false);
        float distance = Vector3.Distance(GetTarget().transform.position, transform.position);
        Vector3 targetDir = (GetTarget().transform.position - transform.position) + Vector3.up / 2 * distance;
        GetComponent<Rigidbody>().AddForce(targetDir.normalized * Mathf.Clamp(distance * 2, 6, 8), ForceMode.VelocityChange);

        // Doesnt set SetAttackingStatus() ???
    }


    public void MoveToTarget(Vector3 target, float aimedBaseSpeed)
    {
        navAgent.destination = target; // Set destination to goal's current position
        if (GetAttackingStatus())
        {
            navAgent.destination = (transform.position * 7 + target) / 8;
        }


        // Variables for seperate tread speeds
        float leftTreadSpeed = 1;
        float rightTreadSpeed = 1;

        float angularVelocity = transform.rotation.eulerAngles.y - oldRotation.y; // Get angle difference from previous frame
        if (angularVelocity > 0) // Checks if enemy is turning left
        {
            rightTreadSpeed /= Mathf.Max(0.01f, angularVelocity); // Reduces right tread speed
        }
        else if (angularVelocity < 0) // Checks if enemy is turning right
        {
            leftTreadSpeed /= Mathf.Max(0.01f, -angularVelocity); // Reduces left tread speed
        }

        // Set new speed based on speed of the treads
        navAgent.speed = Mathf.Min(aimedBaseSpeed * (leftTreadSpeed + rightTreadSpeed) / turnReduction, aimedBaseSpeed);


        // Swap to alternative movement if close enough to target
        if (Vector3.Distance(transform.position, target) < attackDistance)
        {
            nextToSpeed = Mathf.Min(nextToSpeed + 0.02f, 1); // Increase rate of turning 
            navAgent.speed = 0; // Stop movement

            Vector3 targetDir = target - transform.position; // Get target angle to turn towards
            Vector3 newDir = Vector3.RotateTowards(transform.forward, targetDir, nextToSpeed * 0.04f, 0.0f); // Calculate next angle
            transform.rotation = Quaternion.LookRotation(newDir); // Apply rotation
        }
        else
        {
            nextToSpeed = Mathf.Max(nextToSpeed - 0.05f, 0); // Decrease rate of turning 
        }


        angularVelocity = transform.rotation.eulerAngles.y - oldRotation.y;
        oldRotation = transform.rotation.eulerAngles; // Save old angle

        RotateWheels(Mathf.Clamp(angularVelocity + navAgent.speed / 2, -1, 1), Mathf.Clamp(-angularVelocity + navAgent.speed / 2, -1, 1));
    }



    /// <summary>
    /// Spin the attached tread/wheel objects
    /// </summary>
    /// <param name="leftSpeed">Speed of the left tread/wheels</param>
    /// <param name="rightSpeed">Speed of the right tread/wheels</param>
    private void RotateWheels(float leftSpeed, float rightSpeed)
    {
        foreach (GameObject wheel in leftWheels)
        {
            if (wheel.GetComponent<ScrollingTextureController>())
            {
                wheel.GetComponent<ScrollingTextureController>().ScrollSpeed = leftSpeed;
            }
            else
            {
                wheel.GetComponent<SimpleSpin>().spinSpeed = leftSpeed;
            }

        }

        foreach (GameObject wheel in rightWheels)
        {
            if (wheel.GetComponent<ScrollingTextureController>())
            {
                wheel.GetComponent<ScrollingTextureController>().ScrollSpeed = rightSpeed;
            }
            else
            {
                wheel.GetComponent<SimpleSpin>().spinSpeed = rightSpeed;
            }
        }

    }

    public override void GetUp()
    {
        base.GetUp();
        curLaunchCooldown = launchCooldown;
        StartCoroutine(DisableTrail());

    }

    IEnumerator DisableTrail()
    {
        yield return new WaitForSeconds(0.5f);
        launchTrail.enabled = false;
    }


    public override void KnockbackAI(Vector3 forceAndDir, float minimumTime = 0.3F, ForceMode forceMode = ForceMode.VelocityChange, bool playerSourced = true)
    {
        base.KnockbackAI(forceAndDir, minimumTime, forceMode, playerSourced);

        if (RunManager.Instance != null)
        {
            RunManager.Instance.statsHolder.todPunts++;
        }
        
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.transform.CompareTag("Player") && !hasHitPlayer)
        {
            collision.transform.GetComponent<Health>().AddToHealth(-attackDamage);
            GetTarget().GetComponent<IDamageDirection>()?.DamagedFrom(transform.position);
            hasHitPlayer = true;
        }

    }
}
