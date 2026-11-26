using UnityEngine;
using UnityEngine.AI;

public class BurnbyQEnemyAI : EnemyBase
{
    /// <summary>
    /// Position of the gun, used to make gun face the target over the body
    /// </summary>
    [SerializeField]
    private Transform gunPosition;
    /// <summary>
    /// Gun object, rotation is controlled by the gunPosition
    /// </summary>
    [SerializeField]
    private Transform gunObject;
    /// <summary>
    /// Projectile created when attacking
    /// </summary>
    [SerializeField]
    private GameObject projectileObject;


    /// <summary>
    /// Distance at which to stop following
    /// </summary>
    [SerializeField]
    private float minFollowRange = 10;
    /// <summary>
    /// Distance at which to start fleeing
    /// </summary>
    [SerializeField]
    private float maxFleeDistance = 8;
    /// <summary>
    /// Distance at which AI needs to change location due to being stuck
    /// </summary>
    [SerializeField]
    private float maxStuckDistance = 6;
    /// <summary>
    /// Speed multiplier when following target
    /// </summary>
    [SerializeField]
    private float followSpeedMult = 1.5f;
    /// <summary>
    /// Speed multiplier when fleeing from target
    /// </summary>
    [SerializeField]
    private float fleeSpeedMult = 1f;
    /// <summary>
    /// Speed multiplier when unable to move
    /// </summary>
    [SerializeField]
    private float stuckSpeedMult = 1.5f;



    /// <summary>
    /// Enable the ability of moving side to side while in range
    /// </summary>
    [Header("Dodging")]   // =============================================#
    public bool EnableDodge = true;
    /// <summary>
    /// Speed at which the enemy dodges side to side
    /// </summary>
    public float DodgeSpeed = 0.333f;
    /// <summary>
    /// Direction to move whilst in range
    /// </summary>
    private int dodgeDirection = 1;
    /// <summary>
    /// Direction to move whilst in range
    /// </summary>
    private float dodgeSwapTimer = 1;

    /// <summary>
    /// Range of the Enemy
    /// </summary>
    //[Header("Attacking")]   // =============================================#
    //public float damage = 15f;
    /// <summary>
    /// Range to be within before Enemy can start attacking
    /// </summary>
    //[SerializeField]
    //private float attackRange = 15f;
    /// <summary>
    /// Time between initialization of attacks
    /// </summary>
    //[SerializeField]
    //private float attackCooldown = 1.5f;
    /// <summary>
    /// Current Cooldown of attack
    /// </summary>
    //private float curAttackCooldown = 0;
    /// <summary>
    /// Speed applied to projectile
    /// </summary>
    [SerializeField]
    private float projectileSpeed = 10;





    public override void Movement()
    {
        MoveToTarget(GetTarget().transform.position, true); // Move to target
        LookAtTarget(GetTarget().transform.position); // Aiming
    }

    public override void UnalertedMovement()
    {
        if (Vector3.Distance(transform.position, GetStartingPosition()) > 2)
        {
            MoveToTarget(GetStartingPosition(), false); // Move back to start position
            LookAtTarget(GetTarget().transform.position); // Aiming
        }

        //base.UnalertedMovement();
    }

    public override void Attack()
    {
        base.Attack();
        InitiateAttack();

    }




    /// <summary>
    /// Move towards goal then stay a set distance away from it, flee when too close to target
    /// </summary>
    public void MoveToTarget(Vector3 target, bool persuing)
    {
        navAgent.destination = target; // Set destination to goal's current position

        if (!persuing)
        {
            navAgent.speed = movementSpeed * followSpeedMult;
            return;
        }

        if (Vector3.Distance(navAgent.destination, transform.position) > minFollowRange) // Too far away from target
        {
            navAgent.speed = movementSpeed * followSpeedMult;
        }
        else if (Vector3.Distance(navAgent.destination, transform.position) < maxFleeDistance) // Too close to target, start fleeing
        {
            Vector3 targetPos = target - ((target - transform.position).normalized * minFollowRange);

            NavMeshHit myNavHit;
            if (NavMesh.SamplePosition(targetPos, out myNavHit, 100, -1)) // Check if target destination is on navmesh and store nearest point
            {

                if (Vector3.Distance(myNavHit.position, targetPos) > maxStuckDistance) // Target is too close and destination is out of reach, likely stuck in corner
                {
                    Vector3 oldPosition = (target - transform.position).normalized;
                    navAgent.destination = target + (new Vector3(oldPosition.z, oldPosition.y, oldPosition.x) * 30); // Try another position
                    navAgent.speed = movementSpeed * stuckSpeedMult;
                }
                else // Destination is within range to flee to, likely out in the open
                {
                    navAgent.destination = targetPos; // Go to further away point
                    navAgent.speed = movementSpeed * fleeSpeedMult;
                }
            }
        }
        else // Within shooting range and out of fleeing range
        {
            if (EnableDodge) // Start dodging movement
            {
                dodgeSwapTimer -= Time.fixedDeltaTime;
                if (dodgeSwapTimer < 0)
                {
                    dodgeDirection *= -1; // Switch direction
                    dodgeSwapTimer = UnityEngine.Random.Range(1f, 3f); // Set random timer for next switch
                }

                navAgent.destination = transform.position + (2 * dodgeDirection * transform.right); // Target position to the left or right of current position
                navAgent.speed = movementSpeed * DodgeSpeed; // Apply dodge speed
            }
            else // Don't dodge
            {
                navAgent.speed = 0f;
            }

        }

    }


    /// <summary>
    /// Slowly turn towards the target object and adjust gun to target player's Y coord
    /// </summary>
    private void LookAtTarget(Vector3 target)
    {
        Vector3 targetDir = target - gunPosition.position; // Get target angle to turn towards
        Vector3 newDir = Vector3.RotateTowards(gunPosition.forward, targetDir, 0.05f, 0.0f); // Calculate next angle
        transform.rotation = Quaternion.LookRotation(newDir); // Apply rotation


        // I hate math
        Vector3 relativePos = target - gunObject.position;

        Quaternion rotation = Quaternion.LookRotation(relativePos, new Vector3(0, 1, 0));
        gunObject.transform.rotation = rotation * Quaternion.Euler(0, -90, 0);
        gunObject.transform.localRotation = Quaternion.Euler(new Vector3(0, 0, gunObject.transform.localRotation.eulerAngles.z));

    }

    public override bool CheckAttackViability()
    {
        curAttackCooldown -= Time.fixedDeltaTime;

        // Check attack cooldown
        if (curAttackCooldown > 0)
        {
            return false;
        }

        // Check if goal is within range to shoot
        if (Vector3.Distance(transform.position, GetTarget().transform.position) > attackRange)
        {
            return false;
        }

        return true;
    }


    /// <summary>
    /// Create projectile based on gun direction and player position
    /// </summary>
    private void InitiateAttack()
    {
        Vector3 projDir = gunObject.transform.right;

        GameObject projectile = Instantiate(projectileObject, gunPosition.position, Quaternion.identity); // Create projectile
        projectile.GetComponent<Rigidbody>().AddForce(projDir * projectileSpeed, ForceMode.VelocityChange); // Apply directional force

        projectile.GetComponent<ProjectileScript>().ProjectileDamage = attackDamage; // Set damage of projectile
        projectile.GetComponent<ProjectileScript>().SourceForProjectile = transform; // Set damage of projectile

        curAttackCooldown = attackCooldown; // Restart attack cooldown
    }


}
