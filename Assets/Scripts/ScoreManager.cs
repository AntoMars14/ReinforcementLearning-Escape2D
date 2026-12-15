using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public int Points = 0;
    public int Captured = 0;

    public TextMeshProUGUI PointsScoreText;
    public TextMeshProUGUI CapturedScoreText;

    public void AddPoints(int score)
    {
        Points += score;
        UpdateScoreUI();
    }

    public void AddCaptured(int score)
    {
        Captured += score;
        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        PointsScoreText.text = Points.ToString();
        CapturedScoreText.text = Captured.ToString();
    }

    void Start()
    {
        UpdateScoreUI();
    }
}
