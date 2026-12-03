using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class PuzzleWristCalibrator : MonoBehaviour
{
    public enum CalibrationState
    {
        SettingNeutral,
        WaitingForRotation,
        ReturningToNeutral,
        Completed
    }
    private CalibrationState calibrationState = CalibrationState.SettingNeutral;
    [Header("Calibration Settings")]
    public Transform leftWrist;
    public Transform rightWrist;
    private Transform activeHand;
    public int selectedHand;
    public int totalReps = 5;
    public float holdTimeRequired = 3.0f;
    public float neutralThreshHold = 30.0f;
    public float graceTime = 0.5f;

    [Header("Calibration Maths")]
    private Quaternion neutralRotation;
    private int currentReps = 0;
    private float holdTimer = 0.0f;
    private float graceTimer = 0.0f;
    private float maxAngleThisRep = 0.0f;
    private List<float> recordedAngles = new List<float>();

    public string armLabel;

    [Header("UI Elements")]
    public TextMeshProUGUI instructionText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        DetermineActiveHand();
        if(instructionText != null && activeHand != null)
        {
            armLabel = (selectedHand == 0) ? "izquierda" : "derecha";
            instructionText.text = $"Mantén tu mano {armLabel} relajada frente a ti unos segundos...";
        }
        Invoke("SetNeutralRotation", 5.0f);
    }

    void DetermineActiveHand()
    {
        selectedHand = PlayerPrefs.GetInt("SelectedHand", 1);
        if(selectedHand == 0 && leftWrist != null) activeHand = leftWrist;
        else if (selectedHand == 1 && rightWrist != null) activeHand = rightWrist;
        else if(instructionText != null) instructionText.text = "No se encontro una mano activa";
    }

    void SetNeutralRotation()
    {
        if(activeHand != null)
        {
            neutralRotation = activeHand.transform.rotation;
            calibrationState = CalibrationState.WaitingForRotation;
            UpdateUI();
        }
        else if(instructionText != null) instructionText.text = "No se encontro una mano activa";
    }

    void Update()
    {
        if (calibrationState == CalibrationState.Completed || calibrationState == CalibrationState.SettingNeutral || activeHand == null)
        {
            return;
        }
        float currentAngle = Quaternion.Angle(neutralRotation, activeHand.rotation);
        if (calibrationState == CalibrationState.WaitingForRotation)
        {
            bool isValidRotation = (currentAngle > 20.0f) && (currentAngle >= (maxAngleThisRep - 15.0f));
            if (isValidRotation)
            {
                if (currentAngle > maxAngleThisRep) maxAngleThisRep = currentAngle;
                graceTimer = 0.0f;
                holdTimer += Time.deltaTime;
                instructionText.text = $"¡Mantén la muñeca rotada a la {armLabel}!\n{(holdTimeRequired - holdTimer):F1}s\n<size=50%>(Ángulo actual: {currentAngle:F0}°)</size>";
                if (holdTimer >= holdTimeRequired)
                {
                    recordedAngles.Add(maxAngleThisRep);
                    currentReps++;
                    holdTimer = 0.0f;
                    graceTimer = 0.0f;
                    maxAngleThisRep = 0.0f;
                    if (currentReps >= totalReps)
                    {
                        SaveMeanRotation();
                    }
                    else
                    {
                        calibrationState = CalibrationState.ReturningToNeutral;
                    }
                }
            }
            else
            {
                if (holdTimer > 0)
                {
                    graceTimer += Time.deltaTime;
                    if (graceTimer > graceTime)
                    {
                        holdTimer = 0.0f;
                        graceTimer = 0.0f;
                        maxAngleThisRep = 0.0f;
                        UpdateUI();
                    }
                    else
                    {
                        instructionText.text = $"¡Mantén la muñeca rotada a la {armLabel}!\n{(holdTimeRequired - holdTimer):F1}s\n<size=50%>(Ángulo actual: {currentAngle:F0}°)</size>\n<size=50%>(Tiempo de gracia: {(graceTime - graceTimer):F1}s)</size>";
                    }
                }
            }
        }
        else if (calibrationState == CalibrationState.ReturningToNeutral)
        {
            instructionText.text = $"Bien. ({currentReps}/{totalReps})\nRegresa tu muñeca a la posición relajada.\n<size=50%>(Ángulo actual: {currentAngle:F0}° | Meta: {neutralThreshHold:F0}°)</size>";
            if (currentAngle <= neutralThreshHold)
            {
                calibrationState = CalibrationState.WaitingForRotation;
                UpdateUI();
            }
        }
    }

    void SaveMeanRotation()
    {
        calibrationState = CalibrationState.Completed;
        float sum = 0;
        foreach(float angle in recordedAngles) sum += angle;
        float meanAngle = sum / recordedAngles.Count;
        float finalCalibration = Mathf.Clamp(meanAngle, 30.0f, 180.0f);
        PlayerPrefs.SetFloat("MaxPuzzleRotation", finalCalibration);
        PlayerPrefs.Save();
        if(instructionText != null) instructionText.text = $"Calibración existosa. \nRotación máxima promedio: {finalCalibration:F1}°\n\nIniciando terapia...";
        Invoke("LoadNextScene", 3.0f);
    }

    void UpdateUI()
    {
        if(instructionText != null) instructionText.text = $"Gira tu muñeca lo más que puedas a la {armLabel} y sostén el esfuerzo.\nRepetición: {currentReps + 1} de {totalReps}";
    }

    void LoadNextScene()
    {
        SceneManager.LoadScene("Juego2");
        Time.timeScale = 1.0f;
    }
}