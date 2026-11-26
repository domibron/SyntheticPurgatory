using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class RustcakeEnemyAI : EnemyBase
{

    private bool isCharging;

    [SerializeField]
    private float maxDashSpeed = 8;

    [SerializeField]
    private float dashActivationTime = 1f;

    private float dashCharge = 0;

    private float currentdashSpeed = 70;

    /// <summary>
    /// Offset from the pivot point to start the raycast from
    /// </summary>
    [SerializeField]
    private Vector3 viewPointOffset;

    // private float turnReductionMult = 1;

    //private float regularTurnSpeed = 60;

    private float previousSpeed;

    private float dashMinTime = 0.1f;
    private float currentCharging = 0;

    [SerializeField]
    private GameObject[] leftWheels;

    [SerializeField]
    private GameObject[] rightWheels;





    public override void Movement()
    {
        // Mid-charge logic
        if (isCharging)
        {
            HandleCharging();
            return;
        }
        else if (!navAgent.isActiveAndEnabled) { return; }

        // Movement
        if (GetAlertStatus())
        {
            MoveToTarget(GetTarget().transform.position, true);

        }
        else
        {
            if (Vector3.Distance(transform.position, GetStartingPosition()) > 2)
            {
                MoveToTarget(GetStartingPosition(), false); // Move back to start position
            }
            else
            {
                RotateWheels(0, 0);
            }

            MoveToTarget(GetStartingPosition(), false);
            return;
        }

    }

    private void MoveToTarget(Vector3 target, bool persuing)
    {
        int detectedTarget = CalculateChargeCharge();
        Vector3 targetDir = new Vector3(target.x, transform.position.y, target.z) - transform.position; // Get target angle to turn towards
        Vector3 newDir = Vector3.RotateTowards(transform.forward, targetDir, 0.03f, 0.0f); // Calculate next angle

        if (navAgent.isActiveAndEnabled)
        {
            navAgent.destination = target;
        }

        if (!persuing)
        {
            navAgent.speed = movementSpeed;
            navAgent.angularSpeed = 80;

            //oldRotation = transform.rotation.eulerAngles; // Save old angle
            previousSpeed = rb.linearVelocity.magnitude;
            return;
        }

        if (navAgent.remainingDistance < 12)
        {
            switch (detectedTarget)
            {
                case 0:
                    navAgent.speed = movementSpeed;
                    navAgent.angularSpeed = 80;
                    break;
                case 1:
                    transform.rotation = Quaternion.LookRotation(newDir); // Apply rotation
                    navAgent.speed = 0.1f;
                    navAgent.angularSpeed = 0;
                    break;
                case 2:
                    transform.rotation = Quaternion.LookRotation(newDir); // Apply rotation
                    navAgent.speed = 0.1f;
                    navAgent.angularSpeed = 0;
                    break;
            }
        }
        else
        {
            navAgent.speed = movementSpeed;
            navAgent.angularSpeed = 80;
        }

        //oldRotation = transform.rotation.eulerAngles; // Save old angle
        previousSpeed = rb.linearVelocity.magnitude;
    }

    private int CalculateChargeCharge()
    {
        if (navAgent.remainingDistance < 12)
        {
            LayerMask obstacles = LayerMask.GetMask(Constants.DefaultLayer, Constants.PlayerLayer); // Set layers the raycast can be stopped by
            //Vector3 detectDirection = new Vector3(transform.forward.x, Mathf.Clamp(goal.transform.position.y - transform.position.y, -5, 4), transform.forward.z);

            RaycastHit hit; // Get any objects between enemy and target, if not get player (provided they are within reach)
            Physics.SphereCast(transform.position + viewPointOffset, 0.75f, transform.forward, out hit, 12, obstacles);
            if (hit.rigidbody != null) // Make sure something was hit before continuing
            {

                if (hit.rigidbody.CompareTag(Constants.PlayerTag)) // If object found is player
                {
                    dashCharge += Time.fixedDeltaTime;
                    return 2;
                }
                else
                {
                    dashCharge = Mathf.Max(0, dashCharge - Time.fixedDeltaTime * 2);
                }

            }
            else
            {
                dashCharge = Mathf.Max(0, dashCharge - Time.fixedDeltaTime * 2);
            }

            Physics.SphereCast(transform.position + viewPointOffset, 0.75f, (GetTarget().transform.position - (transform.position + viewPointOffset)).normalized, out hit, 12, obstacles);
            if (hit.rigidbody != null) // Make sure something was hit before continuing
            {
                if (hit.rigidbody.CompareTag(Constants.PlayerTag)) // If object found is player
                {
                    dashCharge = Mathf.Max(0, dashCharge - Time.fixedDeltaTime * 2);
                    return 1;
                }
            }

        }

        dashCharge = Mathf.Max(0, dashCharge - Time.fixedDeltaTime * 2);
        return 0;

    }

    private void HandleCharging()
    {
        Vector3 targetDir;
        Vector3 newDir;

        currentCharging += Time.deltaTime;

        if (rb.linearVelocity.magnitude < 0.5f && currentCharging < dashMinTime) { return; }

        if (rb.linearVelocity.magnitude > 2)
        {
            targetDir = new Vector3(GetTarget().transform.position.x, transform.position.y, GetTarget().transform.position.z) - transform.position; // Get target angle to turn towards
            newDir = Vector3.RotateTowards(transform.forward, targetDir, 0.008f, 0.0f); // Calculate next angle
            transform.rotation = Quaternion.LookRotation(newDir); // Apply rotation
        }

        Vector3 targetVel = transform.forward * currentdashSpeed;
        rb.linearVelocity = new Vector3(targetVel.x, rb.linearVelocity.y, targetVel.z);

    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isCharging || rb.linearVelocity.magnitude < 2)
        {
            return;
        }

        // NOTE: Objects can have multiple of these scripts so its not advisable to only check against one due to our based component system.
        if (collision.transform.GetComponent<KickableObject>())
        {
            Vector3 kickDir = collision.transform.position - transform.position;
            collision.transform.GetComponent<IKickable>()?.KickObject(kickDir * rb.linearVelocity.magnitude / 4, ForceMode.VelocityChange);
        }
        else if (collision.transform.GetComponent<Health>())
        {
            collision.transform.GetComponent<Health>().AddToHealth(attackDamage);
            collision.transform.GetComponent<IDamageDirection>()?.DamagedFrom(transform.position);
        }
        else
        {
            if (rb.linearVelocity.magnitude < 0.5f)
            {
                StopCharge(Mathf.Min(previousSpeed / 3, 1.5f));
            }

        }

    }

    
    private IEnumerator ChargeAtTarget()
    {
        float totalChargeTime = 0;
        isCharging = true;
        navAgent.enabled = false;
        rb.angularDamping = 100;
        rb.linearDamping = 0;
        rb.linearVelocity = Vector3.zero;
        currentdashSpeed = maxDashSpeed / 4;

        yield return new WaitForSeconds(0.1f);

        while (currentdashSpeed < maxDashSpeed)
        {
            totalChargeTime += 0.1f;
            if (totalChargeTime > 0.5f)
            {
                currentdashSpeed = Mathf.Min(currentdashSpeed + 0.3f, maxDashSpeed);

            }
            yield return new WaitForSeconds(0.01f);
        }

        yield return new WaitForSeconds(0.3f);

        totalChargeTime = 0;
        while (currentdashSpeed > 0)
        {
            totalChargeTime += 0.1f;
            if (totalChargeTime > 0.5f)
            {
                currentdashSpeed = Mathf.Max(currentdashSpeed - 0.3f, 0);

            }
            yield return new WaitForSeconds(0.01f);
        }


        StopCharge(0);
    }


    private void StopCharge(float stunTime)
    {
        NavMeshHit myNavHit;
        NavMesh.SamplePosition(transform.position - viewPointOffset, out myNavHit, 100, -1);
        if (myNavHit.distance < 2)
        {
            StopCoroutine(ChargeAtTarget());
            isCharging = false;
            navAgent.enabled = true;
            rb.angularDamping = 15;
            rb.linearDamping = 0; //rb.linearDamping = 20;
            rb.linearVelocity = -transform.up;
            dashCharge = 0;
            currentCharging = 0;
            SetStunStatus(true, stunTime);
        }
        else
        {
            isCharging = false;
            rb.freezeRotation = false;
            rb.angularDamping = 0;

        }
    }

    public override void UnalertedMovement()
    {
        base.UnalertedMovement();
    }

    public override bool CheckAttackViability()
    {
        if (dashCharge < dashActivationTime)
        {
            return false;
        }

        if (isCharging)
        {
            return false;
        }

        return true;

    }


    /// <summary>
    /// Spin the attached wheel objects
    /// </summary>
    /// <param name="leftSpeed">Speed of the left wheels</param>
    /// <param name="rightSpeed">Speed of the right wheels</param>
    private void RotateWheels(float leftSpeed, float rightSpeed)
    {
        foreach (GameObject wheel in leftWheels)
        {
            wheel.GetComponent<SimpleSpin>().spinSpeed = leftSpeed;
        }

        foreach (GameObject wheel in rightWheels)
        {
            wheel.GetComponent<SimpleSpin>().spinSpeed = rightSpeed;
        }

    }


    public override void Attack()
    {
        StartCoroutine(ChargeAtTarget());
        //base.Attack();
    }





}
