using System.Collections;
using System.Collections.Generic;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.MLAgents;
using UnityEngine;

[RequireComponent(typeof(Movement))]
public class Player_2 : Agent
{
    private Movement movement;
    //private new Collider2D collider;

    [SerializeField]
    private Transform target;

    [SerializeField]
    private Transform enemy1;

    [SerializeField]
    private Transform enemy2;

    Vector3 startingPosition;
    Vector3 startingPositionEnemy1;
    Vector3 startingPositionEnemy2;

    private float currentDistanceToTarget;
    private float previousDistanceToTarget;

    private float currentDistanceToEnemy1;
    private float previousDistanceToEnemy1;

    private float currentDistanceToEnemy2;
    private float previousDistanceToEnemy2;

    private ScoreManager scoreManager;


    private void Start()
    {
        movement = GetComponent<Movement>();
        //collider = GetComponent<Collider2D>();
        scoreManager = transform.parent.GetComponent<ScoreManager>();
        startingPosition = transform.localPosition;
        startingPositionEnemy1 = enemy1.localPosition;
        startingPositionEnemy2 = enemy2.localPosition;
    }

    public override void OnEpisodeBegin()
    {
        transform.localPosition = startingPosition;
        enemy1.localPosition = startingPositionEnemy1;
        enemy2.localPosition = startingPositionEnemy2;
        RandomTargetPosition();
        ResetState();
        previousDistanceToTarget = Vector3.Distance(transform.localPosition, target.localPosition);
        previousDistanceToEnemy1 = Vector3.Distance(transform.localPosition, enemy1.localPosition);
        previousDistanceToEnemy2 = Vector3.Distance(transform.localPosition, enemy2.localPosition);
    }


    private void RandomTargetPosition()
    {
        var rand = Random.Range(0, 2);
        var rand2 = Random.Range(0, 2);
        if (rand == 0)
        {
            if (rand2 == 0)
            {
                target.localPosition = new Vector2(Random.Range(3f, 8.5f), -8.5f);
            }
            else
            {
                target.localPosition = new Vector2(Random.Range(-7f, -8.5f), 8.5f);
            }
        }
        else
        {
            if (rand2 == 0)
            {
                target.localPosition = new Vector2(-8.5f, Random.Range(4f, 8.5f));
            }
            else
            {
                target.localPosition = new Vector2(8.5f, Random.Range(-4f, -8.5f));
            }
        }
    }


    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.localPosition);
        sensor.AddObservation(target.localPosition);
        sensor.AddObservation(enemy1.localPosition);
        sensor.AddObservation(enemy2.localPosition);
        currentDistanceToTarget = Vector3.Distance(transform.localPosition, target.localPosition);
        sensor.AddObservation(currentDistanceToTarget);
        currentDistanceToEnemy1 = Vector3.Distance(transform.localPosition, enemy1.localPosition);
        sensor.AddObservation(currentDistanceToEnemy1);
        currentDistanceToEnemy2 = Vector3.Distance(transform.localPosition, enemy2.localPosition);
        sensor.AddObservation(currentDistanceToEnemy2);
    }

    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
        var action = actionBuffers.DiscreteActions[0];
        Vector2 direction = Vector2.zero;

        switch (action)
        {
            case 1:
                direction = Vector2.up;  // Su
                break;
            case 2:
                direction = Vector2.down;  // Giù
                break;
            case 3:
                direction = Vector2.left;  // Sinistra
                break;
            case 4:
                direction = Vector2.right;  // Destra
                break;
            default: direction = Vector2.zero; break;
        }

        // Imposta la nuova direzione basata sull'input corrente
        movement.SetDirection(direction);

        
        if(currentDistanceToTarget < previousDistanceToTarget)
        {
            AddReward(0.05f);
        }
        else
        {
            AddReward(-0.01f);
        }

        if (currentDistanceToEnemy1 > previousDistanceToEnemy1)
        {
            AddReward(0.03f);
        }

        if (currentDistanceToEnemy2 > previousDistanceToEnemy2)
        {
            AddReward(0.03f);
        }
        previousDistanceToTarget = currentDistanceToTarget;
        previousDistanceToEnemy1 = currentDistanceToEnemy1;
        previousDistanceToEnemy2 = currentDistanceToEnemy2;
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActionsOut = actionsOut.DiscreteActions;
        discreteActionsOut.Clear();

        if (Input.GetKey(KeyCode.W))
        {
            discreteActionsOut[0] = 1;  // Su
        }
        else if (Input.GetKey(KeyCode.S))
        {
            discreteActionsOut[0] = 2;  // Giù
        }
        else if (Input.GetKey(KeyCode.A))
        {
            discreteActionsOut[0] = 3;  // Sinistra
        }
        else if (Input.GetKey(KeyCode.D))
        {
            discreteActionsOut[0] = 4;  // Destra
        }
    }

    public void ResetState()
    {
        //enabled = true;
        //collider.enabled = true;
        movement.ResetState();
        //gameObject.SetActive(true);
    }


    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Target")
        {
            SetReward(1.0f);
            foreach (var enemy in transform.parent.GetComponentsInChildren<Enemy_2>())
            {
                enemy.SetReward(-0.5f);
                enemy.EndEpisode();
            };
            scoreManager.AddPoints(1);
            EndEpisode();
        }
    }

    public void End()
    {
        SetReward(-1.0f);
        scoreManager.AddCaptured(1);
        EndEpisode();
    }
}