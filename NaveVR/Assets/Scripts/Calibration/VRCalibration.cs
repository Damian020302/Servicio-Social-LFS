using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class VRCalibration : MonoBehaviour
{
    public enum CalibrationState
    {
        SettingNeutral,
        WaitingForStretch,
        ReturningToNeutral,
        Completed,
        Transitioning
    }
    private CalibrationState calibrationState = CalibrationState.SettingNeutral;

    public enum CalibrationPhase
    {
        LeftArm,
        RightArm,
        Done
    }
    private CalibrationPhase currentPhase = CalibrationPhase.LeftArm;

    [Header("Calibration Settings")]
    [Tooltip("The center of the player")] public Transform playerCenter;
    [Tooltip("The reference object for measuring distance")] public Transform leftWrist;
    [Tooltip("The reference object for measuring distance")] public Transform rightWrist;
    private bool useLeftArm = false;
    private bool useRightArm = false;
    private Transform activeHand;
    public string currentArmName;
    public int totalReps = 3;
    [Tooltip("Time the arm must be held stretched")] public float holdTimeRequired = 3.0f;
    public float graceTime = 0.5f;

    [Header("Medical Measurements")]
    [Tooltip("Arm length from shoulder to elbow")]
    public float upperArmLength = 0.30f;
    [Tooltip("Arm length from elbow to wrist")]
    public float foreArmLength = 0.25f;

    [Header("Calibration Maths")]
    private int currentReps = 0;
    [Tooltip("Minimum distance in meters to start measuring")] public float minDist = 0.30f;
    [Tooltip("Distance the arm must return to count the repetition")] public float returnDist = 0.15f;
    private float holdTimer = 0.0f;
    private float graceTimer = 0.0f;
    private float maxDistanceThisRep = 0.0f;
    private List<float> recordedDistancesL = new List<float>();
    private List<float> recordedDistancesR = new List<float>();

    [Header("UI Elements")]
    public TextMeshProUGUI instructionText;

    void Start()
    {
        if(instructionText != null) instructionText.text = "Mantén tu brazo relajado frente a ti unos segundos...";
        DetermineActiveHand();
        Invoke("StartCalibrationSequence", 5.0f);
    }

    void DetermineActiveHand()
    {
        int selectedHand = PlayerPrefs.GetInt("SelectedHand", 1);
        if (selectedHand == 0 && leftWrist != null)
        {
            useLeftArm = true;
            useRightArm = false;
        }
        else if (selectedHand == 1 && rightWrist != null)
        {
            useRightArm = true;
            useLeftArm = false;
        }
        else if (selectedHand == 2 && leftWrist != null && rightWrist != null)
        {
            useLeftArm = true;
            useRightArm = true;
        }
        else instructionText.text = "No se encontro una mano activa";    
    }

    void StartCalibrationSequence()
    {
        if(useLeftArm)
        {
            currentPhase = CalibrationPhase.LeftArm;
            activeHand = leftWrist;
            currentArmName = "Izquierdo";
        }
        else if(useRightArm)
        {
            currentPhase = CalibrationPhase.RightArm;
            activeHand = rightWrist;
            currentArmName = "Derecho";
        }
        else
        {
            currentPhase = CalibrationPhase.Done;
            SaveMeanDistance();
            return;
        }
        ResetRepTracking();
        calibrationState = CalibrationState.WaitingForStretch;
        UpdateUI();
    }

    void ResetRepTracking()
    {
        currentReps = 0;
        holdTimer = 0.0f;
        graceTimer = 0.0f;
        maxDistanceThisRep = 0.0f;
    }

    void Update()
    {
        if(calibrationState == CalibrationState.Completed || calibrationState == CalibrationState.SettingNeutral || playerCenter == null) return;
        float currentDistance = Vector3.Distance(playerCenter.position, activeHand.position);
        currentArmName = (currentPhase == CalibrationPhase.LeftArm) ? "Izquierdo" : "Derecho";
        if(calibrationState == CalibrationState.WaitingForStretch)
        {
            bool isValidStretch = (currentDistance > minDist) && (currentDistance >= (maxDistanceThisRep - 0.05f));
            if(isValidStretch)
            {
                if(currentDistance > maxDistanceThisRep) maxDistanceThisRep = currentDistance;
                graceTimer = 0.0f;
                holdTimer += Time.deltaTime;
                instructionText.text = $"¡Mantén el brazo {currentArmName} estirado!\n{(holdTimeRequired - holdTimer):F1}s\n<size=50%>(Distancia: {currentDistance:F2}m)</size>";
                if(holdTimer >= holdTimeRequired)
                {
                    if(currentPhase == CalibrationPhase.LeftArm) recordedDistancesL.Add(maxDistanceThisRep);
                    else if(currentPhase == CalibrationPhase.RightArm) recordedDistancesR.Add(maxDistanceThisRep);
                    currentReps++;
                    holdTimer = 0.0f;
                    graceTimer = 0.0f;
                    if(currentReps >= totalReps) AdvancePhase();
                    else calibrationState = CalibrationState.ReturningToNeutral;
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
                        maxDistanceThisRep = 0.0f;
                        UpdateUI();
                    }
                    else
                    {
                        instructionText.text = $"¡Mantén el brazo {currentArmName} estirado!\n{(holdTimeRequired - holdTimer):F1}s\n<size=50%>(Distancia: {currentDistance:F2}m)</size>\n<size=50%>(Tiempo de gracia: {(graceTime - graceTimer):F1}s)</size>";
                    }
                }
            }
        }
        else if(calibrationState == CalibrationState.ReturningToNeutral)
        {
            float targetReturnDist = Mathf.Max(maxDistanceThisRep - returnDist, minDist);
            instructionText.text = $"Bien. ({currentReps}/{totalReps})\nRelaja tu brazo {currentArmName}.\n<size=50%>(Distancia: {currentDistance:F2}m)</size>";
            if(currentDistance <= returnDist /*targetReturnDist*/ || currentDistance < minDist)
            {
                calibrationState = CalibrationState.WaitingForStretch;
                maxDistanceThisRep = 0.0f;
                calibrationState = CalibrationState.WaitingForStretch;
                UpdateUI();
            }
        }
    }

    void AdvancePhase()
    {
        calibrationState = CalibrationState.Transitioning;
        if(currentPhase == CalibrationPhase.LeftArm && useRightArm)
        {
            if(instructionText != null) instructionText.text = "¡Excelente!\nAhora vamos a calibrar el brazo Derecho.\nPreparate...";
            currentPhase = CalibrationPhase.RightArm;
            activeHand = rightWrist;
            currentArmName = "Derecho";
            Invoke("StartNextArm", 4.0f);
        }
        else
        {
            currentPhase = CalibrationPhase.Done;
            SaveMeanDistance();
        }
    }

    void StartNextArm()
    {
        ResetRepTracking();
        calibrationState = CalibrationState.WaitingForStretch;
        UpdateUI();
    }

    /// <summary>
    /// Saves the mean distances and elbow angles to PlayerPrefs. If only one arm is used, it copies the values to the other arm.
    /// </summary>
    void SaveMeanDistance()
    {
        calibrationState = CalibrationState.Completed;
        float finalRadioL = 0.2f;
        float finalRadioR = 0.2f;
        if(recordedDistancesL.Count > 0)
        {
            float sumDistL = 0.0f;
            foreach(float dist in recordedDistancesL) sumDistL += dist;
            finalRadioL = Mathf.Max((sumDistL / recordedDistancesL.Count) - 0.05f, 0.2f);
        }
        if(recordedDistancesR.Count > 0)
        {
            float sumDistR = 0.0f;
            foreach(float dist in recordedDistancesR) sumDistR += dist;
            finalRadioR = Mathf.Max((sumDistR / recordedDistancesR.Count) - 0.05f, 0.2f);
        }
        if(useLeftArm && !useRightArm)
        {
            finalRadioR = finalRadioL;
        }
        if(useRightArm && !useLeftArm)
        {
            finalRadioL = finalRadioR;
        }
        PlayerPrefs.SetFloat("PlayerRadiusL", finalRadioL);
        PlayerPrefs.SetFloat("PlayerRadiusR", finalRadioR);
        PlayerPrefs.SetFloat("PlayerRadius", Mathf.Max(finalRadioL, finalRadioR));
        PlayerPrefs.Save();
        if (instructionText != null) instructionText.text = $"Calibración completa.\nRadio Izquierdo:{finalRadioL:F2}m\nRadio Derecho:{finalRadioR:F2}m\nIniciando terapia...";
        Invoke("LoadNextScene", 3.0f);
    }

    void LoadNextScene()
    {
        SceneManager.LoadScene("Enemigos");
        Time.timeScale = 1.0f;
    }

    /// <summary>
    /// Updates the UI with the current instruction and repetition count.
    /// </summary>
    void UpdateUI()
    {
        if(instructionText != null) instructionText.text = $"Estira tu brazo {currentArmName} lo más que puedas y sostén la posición.\nRepetición: {currentReps + 1} de {totalReps}";
    }
}