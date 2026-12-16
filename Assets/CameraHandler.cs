using UnityEngine;

public class CameraHandler : MonoBehaviour
{

    public static CameraHandler Instance;

    [SerializeField] Vector3 MainPosition;
    [SerializeField] Vector3 MainRotationEuler;

    [SerializeField] Vector3 TextPosition;
    [SerializeField] Vector3 TextRotationEuler;


    Vector3 GoalLoc;
    Vector3 GoalRotation;

    private void Awake()
    {
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

        gameObject.transform.position = Vector3.Lerp(this.transform.position, GoalLoc, Time.deltaTime * 5);
        gameObject.transform.rotation = Quaternion.Slerp(this.transform.rotation, Quaternion.Euler(GoalRotation), Time.deltaTime * 5);

    }

    public void GoToMainPosition()
    {

        GoalLoc = MainPosition;
        GoalRotation = MainRotationEuler;

    }

    public void GoToTextPosition()
    {

        GoalLoc = TextPosition;
        GoalRotation = TextRotationEuler;

    }


}
