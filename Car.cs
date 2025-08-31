using UnityEngine;

[CreateAssetMenu(fileName = "New Car", menuName = "Car")]
public class Car : ScriptableObject
{
    public new string name;
    [Tooltip("The maximum speed that the car can reach in km/h")][Range(20, 190)]public int maxSpeed = 90;
    [Tooltip("The maximum speed that the car can reach while going on reverse in km/h")][Range(10, 120)]public int maxReverseSpeed = 45;
    [Tooltip("How fast the car can accelerate. 1 is a slow acceleration and 10 is the fastest")][Range(1, 10)]public int accelerationMultiplier = 2;
    [Tooltip("The maximum angle that the tires can reach while rotating the steering wheel")][Range(10, 45)]public int maxSteeringAngle = 27; 
    [Tooltip("How fast the steering wheel turns")][Range(0.1f, 1f)]public float steeringSpeed = 0.5f;
    [Tooltip("The strength of the wheel brakes")][Range(100, 600)]public int brakeForce = 350;
    [Tooltip("How fast the car decelerates when the user is not using the throttle")][Range(1, 10)]public int decelerationMultiplier = 2;
    [Tooltip("How much grip the car loses when the user hit the handbrake")][Range(1, 10)]public int handbrakeDriftMultiplier = 5;
    [Tooltip("The weight of the car")][Range(1, 5000)]public float carWeight = 500f;
    [Tooltip("This is a vector that contains the center of mass of the car")]public Vector3 bodyMassCenter; 
    //I recommend to set this value to the points x = 0 and z = 0 of your car.You can select the value that you want in the y axis.
    // However, you must notice that the higher this value is, the more unstable the car becomes.Usually the y value goes from 0 to 1.5.

    [Tooltip("The Engine Sound")]public AudioClip engine_audio;
    [Tooltip("The Drift Sound")]public AudioClip drift_audio;

    public Color color = Color.white;

}//class
