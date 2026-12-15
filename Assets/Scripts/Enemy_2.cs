using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

[RequireComponent(typeof(Movement))]
public class Enemy_2 : Agent
{

    private Movement movement;
    //private new Collider2D collider;

    [SerializeField]
    private Transform targetPlayer;

    [SerializeField]
    private Transform target;

    Vector3 startingPosition;

    private float currentDistancePlayerToTarget;
    private float previousDistancePlayerToTarget;

    private float currentDistanceToPlayer;
    private float previousDistanceToPlayer;


    private void Start()
    {
        movement = GetComponent<Movement>();
        //collider = GetComponent<Collider2D>();
        startingPosition = transform.localPosition;
    }

    public override void OnEpisodeBegin()
    {
        movement.ResetState();
        //gameObject.SetActive(true);
        transform.localPosition = startingPosition;
        previousDistancePlayerToTarget = Vector3.Distance(targetPlayer.localPosition,target.localPosition);
        previousDistanceToPlayer = Vector3.Distance(transform.localPosition, targetPlayer.localPosition);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.localPosition);
        sensor.AddObservation(targetPlayer.localPosition);
        sensor.AddObservation(target.localPosition);
        currentDistanceToPlayer = Vector3.Distance(transform.localPosition, targetPlayer.localPosition);
        sensor.AddObservation(currentDistanceToPlayer);
        currentDistancePlayerToTarget = Vector3.Distance(targetPlayer.localPosition, target.localPosition);
        sensor.AddObservation(currentDistancePlayerToTarget);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        var Action = actions.DiscreteActions[0];
        Vector2 direction = Vector2.zero;
        switch (Action)
        {
            case 1:
                direction = Vector2.up;
                break;
            case 2:
                direction = Vector2.down;
                break;
            case 3:
                direction = Vector2.left;
                break;
            case 4:
                direction = Vector2.right;
                break;
            default:
                direction = Vector2.zero;
                break;
        }
        movement.SetDirection(direction);




        if (currentDistanceToPlayer < previousDistanceToPlayer)
        {
            AddReward(0.05f);
        }
        else
        {
            AddReward(-0.01f);
        }

        if (currentDistancePlayerToTarget < previousDistancePlayerToTarget)
        {
            AddReward(-0.001f);
        }

        AddReward((-1.00f / MaxStep)* (StepCount/250));

        previousDistanceToPlayer = currentDistanceToPlayer;
        previousDistancePlayerToTarget = currentDistancePlayerToTarget;

    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            SetReward(1.0f);
            collision.collider.GetComponent<Player_2>().End();
            EndEpisode();
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var discreteActionsOut = actionsOut.DiscreteActions;
        discreteActionsOut.Clear();

        if (Input.GetKey(KeyCode.UpArrow))
        {
            discreteActionsOut[0] = 1;  // Su
        }
        else if (Input.GetKey(KeyCode.DownArrow))
        {
            discreteActionsOut[0] = 2;  // Giù
        }
        else if (Input.GetKey(KeyCode.LeftArrow))
        {
            discreteActionsOut[0] = 3;  // Sinistra
        }
        else if (Input.GetKey(KeyCode.RightArrow))
        {
            discreteActionsOut[0] = 4;  // Destra
        }

    }

}
