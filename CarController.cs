using System;
using UnityEngine;

public class CarController : MonoBehaviour
{
  private InputHandler m_input;
  private AudioHandler m_audio;
  [SerializeField]private Car m_car;

  public bool can_drive = true;

  private int m_maxSpeed;
  private int m_maxReverseSpeed;
  private int m_accelerationMultiplier;
  private int m_maxSteeringAngle;
  private float m_steeringSpeed;
  private int m_brakeForce;
  private int m_decelerationMultiplier;
  private int m_handbrakeDriftMultiplier;
  private Vector3 m_bodyMassCenter;

  [Header("WHEELS")]
  /*
  The following variables are used to store the wheels' data of the car. We need both the mesh-only game objects and wheel
  collider components of the wheels. The wheel collider components and 3D meshes of the wheels cannot come from the same
  game object; they must be separate game objects.
  */
  [Tooltip("FLW Mesh")][SerializeField]private GameObject m_frontLeftMesh;
  [Tooltip("FLW Collider")][SerializeField]private WheelCollider m_frontLeftCollider;
  [Tooltip("FRW Mesh")][SerializeField]private GameObject m_frontRightMesh;
  [Tooltip("FRW Collider")][SerializeField]private WheelCollider m_frontRightCollider;
  [Tooltip("RLW Mesh")][SerializeField]private GameObject m_rearLeftMesh;
  [Tooltip("RLW Collider")][SerializeField]private WheelCollider m_rearLeftCollider;
  [Tooltip("RRW Mesh")][SerializeField]private GameObject m_rearRightMesh;
  [Tooltip("RRW Collider")][SerializeField]private WheelCollider m_rearRightCollider;

  [Header("VFX")]//The following variable lets you to set up particle systems in your car
  [Tooltip("Smoke VFX for Rear Left Wheel")][SerializeField]private ParticleSystem m_SmokeRLW;
  [Tooltip("Smoke VFX for Rear Right Wheel")][SerializeField]private ParticleSystem m_SmokeRRW;

  // The following trail renderers are used as tire skids when the car loses traction.
  [Tooltip("Rear Left Wheel Skid Mark")][SerializeField]private TrailRenderer m_SkidRLW;
  [Tooltip("Rear Right Wheel Skid Mark")][SerializeField]private TrailRenderer m_SkidRRW;
  [SerializeField]private bool m_useEffects = true;

  [Header("AUDIO")]//Audio for the car like engine or tire screech sounds.
  [SerializeField]private bool m_useSounds = true;
  [Tooltip("Stores the sound of the car engine")]private AudioSource m_carEngineSound; 
  [Tooltip("Stores the sound of the tire screech (when the car is drifting)")]private AudioSource m_driftSound;
  private AudioClip m_engineClip, m_driftClip;
  private float m_initialCarEngineSoundPitch; // Used to store the initial pitch of the car engine sound.

  //CAR DATA
  private float m_carSpeed; // Used to store the speed of the car.
  private bool m_isDrifting; // Used to know whether the car is drifting or not.
  private bool m_isTractionLocked; // Used to know whether the traction of the car is locked or not.

  /*
  IMPORTANT: The following variables should not be modified manually since their values are automatically given via script.
  */
  private Rigidbody m_carRigidbody; // Stores the car's rigidbody.
  private float m_steeringAxis; // Used to know whether the steering wheel has reached the maximum value. It goes from -1 to 1.
  private float m_throttleAxis; // Used to know whether the throttle has reached the maximum value. It goes from -1 to 1.
  private float m_driftingAxis;
  private float m_localVelocityZ;
  private float m_localVelocityX;
  private bool m_deceleratingCar;
  /*
  The following variables are used to store information about sideways friction of the wheels (such as
  extremumSlip,extremumValue, asymptoteSlip, asymptoteValue and stiffness). We change this values to
  make the car to start drifting.
  */
  private WheelFrictionCurve m_FLwheelFriction;
  private float m_FLWextremumSlip;
  private WheelFrictionCurve m_FRwheelFriction;
  private float FRWextremumSlip;
  private WheelFrictionCurve m_RLwheelFriction;
  private float m_RLWextremumSlip;
  private WheelFrictionCurve m_RRwheelFriction;
  private float m_RRWextremumSlip;

  private void Awake()
  {
    m_input = FindObjectOfType<InputHandler>();
    m_audio = FindObjectOfType<AudioHandler>();

    m_carRigidbody = gameObject.GetComponent<Rigidbody>();
    m_carRigidbody.mass = m_car.carWeight;

    m_maxSpeed = m_car.maxSpeed;
    m_maxReverseSpeed = m_car.maxReverseSpeed;
    m_accelerationMultiplier = m_car.accelerationMultiplier;
    m_maxSteeringAngle = m_car.maxSteeringAngle;
    m_steeringSpeed = m_car.steeringSpeed;
    m_brakeForce = m_car.brakeForce;
    m_decelerationMultiplier = m_car.decelerationMultiplier;
    m_handbrakeDriftMultiplier = m_car.handbrakeDriftMultiplier;
    m_bodyMassCenter = m_car.bodyMassCenter;

    m_carEngineSound = transform.GetChild(0).gameObject.AddComponent<AudioSource>(); //nb this has to play on Awake and loop
    m_carEngineSound.playOnAwake = true;
    m_carEngineSound.loop = true;

    m_driftSound = transform.GetChild(1).gameObject.AddComponent<AudioSource>(); //nb this has to loop but not play on awake
    m_driftSound.playOnAwake = false;
    m_driftSound.loop = true;

    m_engineClip = m_car.engine_audio;
    m_driftClip = m_car.drift_audio;

    m_carEngineSound.clip = m_engineClip;
    m_driftSound.clip = m_driftClip;

    m_audio.PlayAudio(m_carEngineSound, m_engineClip, m_audio.sfx_volume);

  }//awake

  // Start is called before the first frame update
  private void Start()
  {
    //set our center of mass to that of the car
    m_carRigidbody.centerOfMass = m_bodyMassCenter;

    //Initial setup to calculate the drift value of the car. This part could look a bit
    //complicated, but do not be afraid, the only thing we're doing here is to save the default
    //friction values of the car wheels so we can set an appropiate drifting value later.
    m_FLwheelFriction = new WheelFrictionCurve ();
      m_FLwheelFriction.extremumSlip = m_frontLeftCollider.sidewaysFriction.extremumSlip;
      m_FLWextremumSlip = m_frontLeftCollider.sidewaysFriction.extremumSlip;
      m_FLwheelFriction.extremumValue = m_frontLeftCollider.sidewaysFriction.extremumValue;
      m_FLwheelFriction.asymptoteSlip = m_frontLeftCollider.sidewaysFriction.asymptoteSlip;
      m_FLwheelFriction.asymptoteValue = m_frontLeftCollider.sidewaysFriction.asymptoteValue;
      m_FLwheelFriction.stiffness = m_frontLeftCollider.sidewaysFriction.stiffness;
    m_FRwheelFriction = new WheelFrictionCurve ();
      m_FRwheelFriction.extremumSlip = m_frontRightCollider.sidewaysFriction.extremumSlip;
      FRWextremumSlip = m_frontRightCollider.sidewaysFriction.extremumSlip;
      m_FRwheelFriction.extremumValue = m_frontRightCollider.sidewaysFriction.extremumValue;
      m_FRwheelFriction.asymptoteSlip = m_frontRightCollider.sidewaysFriction.asymptoteSlip;
      m_FRwheelFriction.asymptoteValue = m_frontRightCollider.sidewaysFriction.asymptoteValue;
      m_FRwheelFriction.stiffness = m_frontRightCollider.sidewaysFriction.stiffness;
    m_RLwheelFriction = new WheelFrictionCurve ();
      m_RLwheelFriction.extremumSlip = m_rearLeftCollider.sidewaysFriction.extremumSlip;
      m_RLWextremumSlip = m_rearLeftCollider.sidewaysFriction.extremumSlip;
      m_RLwheelFriction.extremumValue = m_rearLeftCollider.sidewaysFriction.extremumValue;
      m_RLwheelFriction.asymptoteSlip = m_rearLeftCollider.sidewaysFriction.asymptoteSlip;
      m_RLwheelFriction.asymptoteValue = m_rearLeftCollider.sidewaysFriction.asymptoteValue;
      m_RLwheelFriction.stiffness = m_rearLeftCollider.sidewaysFriction.stiffness;
    m_RRwheelFriction = new WheelFrictionCurve ();
      m_RRwheelFriction.extremumSlip = m_rearRightCollider.sidewaysFriction.extremumSlip;
      m_RRWextremumSlip = m_rearRightCollider.sidewaysFriction.extremumSlip;
      m_RRwheelFriction.extremumValue = m_rearRightCollider.sidewaysFriction.extremumValue;
      m_RRwheelFriction.asymptoteSlip = m_rearRightCollider.sidewaysFriction.asymptoteSlip;
      m_RRwheelFriction.asymptoteValue = m_rearRightCollider.sidewaysFriction.asymptoteValue;
      m_RRwheelFriction.stiffness = m_rearRightCollider.sidewaysFriction.stiffness;

      // We save the initial pitch of the car engine sound.
      if(m_carEngineSound != null){
        m_initialCarEngineSoundPitch = m_carEngineSound.pitch;
      }

      if(m_useSounds){
        InvokeRepeating("CarSounds", 0f, 0.1f);
      }else if(!m_useSounds){
        if(m_carEngineSound != null){
          m_carEngineSound.Stop();
        }
        if(m_driftSound != null){
          m_driftSound.Stop();
        }
      }

      if(!m_useEffects){
        if(m_SmokeRLW != null){
          m_SmokeRLW.Stop();
        }
        if(m_SmokeRRW != null){
          m_SmokeRRW.Stop();
        }
        if(m_SkidRLW != null){
          m_SkidRLW.emitting = false;
        }
        if(m_SkidRRW != null){
          m_SkidRRW.emitting = false;
        }
      }

  }//start

  // Update is called once per frame
  private void Update()
  {
    // We determine the speed of the car.
    m_carSpeed = (2 * Mathf.PI * m_frontLeftCollider.radius * m_frontLeftCollider.rpm * 60) / 1000;
    // Save the local velocity of the car in the x axis. Used to know if the car is drifting.
    m_localVelocityX = transform.InverseTransformDirection(m_carRigidbody.velocity).x;
    // Save the local velocity of the car in the z axis. Used to know if the car is going forward or backwards.
    m_localVelocityZ = transform.InverseTransformDirection(m_carRigidbody.velocity).z;

    //CAR PHYSICS

    /*
    In this part of the code we specify what the car needs to do if the user presses W (throttle), S (reverse),
    A (turn left), D (turn right) or Space bar (handbrake).
    */

    if(can_drive){
      if(m_input.drive.ReadValue<float>() > 0){
      CancelInvoke("DecelerateCar");
      m_deceleratingCar = false;
      GoForward();
      }
      if(m_input.reverse.ReadValue<float>() > 0){
        CancelInvoke("DecelerateCar");
        m_deceleratingCar = false;
        GoReverse();
      }

      if(m_input.turn.ReadValue<Vector2>().x < 0)TurnLeft();
      if(m_input.turn.ReadValue<Vector2>().x > 0)TurnRight();

      if(m_input.drift.ReadValue<float>() > 0){
        CancelInvoke("DecelerateCar");
        m_deceleratingCar = false;
        Handbrake();
      }

      // We call the method AnimateWheelMeshes() in order to match the wheel collider movements with the 3D meshes of the wheels.
      AnimateWheelMeshes();

    }//if we are allowed to drive
    else{
      InvokeRepeating("DecelerateCar", 0f, 0.1f);
      m_deceleratingCar = true;
    }

    if(m_input.drift.ReadValue<float>() <= 0)RecoverTraction();
    if(m_input.drive.ReadValue<float>() == 0 && m_input.reverse.ReadValue<float>() == 0)ThrottleOff();

    if((m_input.drive.ReadValue<float>() == 0 && m_input.reverse.ReadValue<float>() == 0) && m_input.drift.ReadValue<float>() == 0 && !m_deceleratingCar){
      InvokeRepeating("DecelerateCar", 0f, 0.1f);
      m_deceleratingCar = true;
    }
    if(m_input.turn.ReadValue<Vector2>().x == 0 && m_steeringAxis != 0f)ResetSteeringAngle();

    //we should also constantly update the car volume to match the sfx volume in audio handler when we are in the car
    m_carEngineSound.volume = m_audio.sfx_volume;
    m_driftSound.volume = m_audio.sfx_volume;

  }//update

  // This method controls the car sounds. For example, the car engine will sound slow when the car speed is low because the
  // pitch of the sound will be at its lowest point. On the other hand, it will sound fast when the car speed is high because
  // the pitch of the sound will be the sum of the initial pitch + the car speed divided by 100f.
  // Apart from that, the m_driftSound will play whenever the car starts drifting or losing traction.
  private void CarSounds(){

    if(m_useSounds){
      try{
        if(m_carEngineSound != null){
          float engineSoundPitch = m_initialCarEngineSoundPitch + (Mathf.Abs(m_carRigidbody.velocity.magnitude) / 25f);
          m_carEngineSound.pitch = engineSoundPitch;
        }
        if((m_isDrifting) || (m_isTractionLocked && Mathf.Abs(m_carSpeed) > 12f)){
          if(!m_driftSound.isPlaying){
            m_driftSound.Play();
          }
        }else if((!m_isDrifting) && (!m_isTractionLocked || Mathf.Abs(m_carSpeed) < 12f)){
          m_driftSound.Stop();
        }
      }catch(Exception ex){
        Debug.LogWarning(ex);
      }
    }else if(!m_useSounds){
      if(m_carEngineSound != null && m_carEngineSound.isPlaying){
        m_carEngineSound.Stop();
      }
      if(m_driftSound != null && m_driftSound.isPlaying){
        m_driftSound.Stop();
      }
    }

  }//car sounds

  //The following method turns the front car wheels to the left. The speed of this movement will depend on the m_steeringSpeed variable.
  private void TurnLeft(){
    m_steeringAxis = m_steeringAxis - (Time.deltaTime * 10f * m_steeringSpeed);
    if(m_steeringAxis < -1f){
      m_steeringAxis = -1f;
    }
    var steeringAngle = m_steeringAxis * m_maxSteeringAngle;
    m_frontLeftCollider.steerAngle = Mathf.Lerp(m_frontLeftCollider.steerAngle, steeringAngle, m_steeringSpeed);
    m_frontRightCollider.steerAngle = Mathf.Lerp(m_frontRightCollider.steerAngle, steeringAngle, m_steeringSpeed);
  }//turn left

  //The following method turns the front car wheels to the right. The speed of this movement will depend on the m_steeringSpeed variable.
  private void TurnRight(){
    m_steeringAxis = m_steeringAxis + (Time.deltaTime * 10f * m_steeringSpeed);
    if(m_steeringAxis > 1f){
      m_steeringAxis = 1f;
    }
    var steeringAngle = m_steeringAxis * m_maxSteeringAngle;
    m_frontLeftCollider.steerAngle = Mathf.Lerp(m_frontLeftCollider.steerAngle, steeringAngle, m_steeringSpeed);
    m_frontRightCollider.steerAngle = Mathf.Lerp(m_frontRightCollider.steerAngle, steeringAngle, m_steeringSpeed);
  }//turn right

  //The following method takes the front car wheels to their default position (rotation = 0). The speed of this movement will depend
  // on the m_steeringSpeed variable.
  private void ResetSteeringAngle(){
    if(m_steeringAxis < 0f){
      m_steeringAxis = m_steeringAxis + (Time.deltaTime * 10f * m_steeringSpeed);
    }else if(m_steeringAxis > 0f){
      m_steeringAxis = m_steeringAxis - (Time.deltaTime * 10f * m_steeringSpeed);
    }
    if(Mathf.Abs(m_frontLeftCollider.steerAngle) < 1f){
      m_steeringAxis = 0f;
    }
    var steeringAngle = m_steeringAxis * m_maxSteeringAngle;
    m_frontLeftCollider.steerAngle = Mathf.Lerp(m_frontLeftCollider.steerAngle, steeringAngle, m_steeringSpeed);
    m_frontRightCollider.steerAngle = Mathf.Lerp(m_frontRightCollider.steerAngle, steeringAngle, m_steeringSpeed);
  }//reset steering angle

  // This method matches both the position and rotation of the WheelColliders with the WheelMeshes.
  private void AnimateWheelMeshes(){
    try{
      Quaternion FLWRotation;
      Vector3 FLWPosition;
      m_frontLeftCollider.GetWorldPose(out FLWPosition, out FLWRotation);
      m_frontLeftMesh.transform.position = FLWPosition;
      m_frontLeftMesh.transform.rotation = FLWRotation;

      Quaternion FRWRotation;
      Vector3 FRWPosition;
      m_frontRightCollider.GetWorldPose(out FRWPosition, out FRWRotation);
      m_frontRightMesh.transform.position = FRWPosition;
      m_frontRightMesh.transform.rotation = FRWRotation;

      Quaternion RLWRotation;
      Vector3 RLWPosition;
      m_rearLeftCollider.GetWorldPose(out RLWPosition, out RLWRotation);
      m_rearLeftMesh.transform.position = RLWPosition;
      m_rearLeftMesh.transform.rotation = RLWRotation;

      Quaternion RRWRotation;
      Vector3 RRWPosition;
      m_rearRightCollider.GetWorldPose(out RRWPosition, out RRWRotation);
      m_rearRightMesh.transform.position = RRWPosition;
      m_rearRightMesh.transform.rotation = RRWRotation;
    }catch(Exception ex){
      Debug.LogWarning(ex);
    }
  }//animate wheel meshes


  // This method apply positive torque to the wheels in order to go forward.
  private void GoForward(){
    //If the forces aplied to the rigidbody in the 'x' asis are greater than
    //3f, it means that the car is losing traction, then the car will start emitting particle systems.
    if(Mathf.Abs(m_localVelocityX) > 2.5f){
      m_isDrifting = true;
      DriftVFX();
    }else{
      m_isDrifting = false;
      DriftVFX();
    }
    // The following part sets the throttle power to 1 smoothly.
    m_throttleAxis = m_throttleAxis + (Time.deltaTime * 3f);
    if(m_throttleAxis > 1f){
      m_throttleAxis = 1f;
    }
    //If the car is going backwards, then apply brakes in order to aprivate void strange
    //behaviours. If the local velocity in the 'z' axis is less than -1f, then it
    //is safe to apply positive torque to go forward.
    if(m_localVelocityZ < -1f){
      Brakes();
    }else{
      if(Mathf.RoundToInt(m_carSpeed) < m_maxSpeed){
        //Apply positive torque in all wheels to go forward if m_maxSpeed has not been reached.
        m_frontLeftCollider.brakeTorque = 0;
        m_frontLeftCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
        m_frontRightCollider.brakeTorque = 0;
        m_frontRightCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
        m_rearLeftCollider.brakeTorque = 0;
        m_rearLeftCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
        m_rearRightCollider.brakeTorque = 0;
        m_rearRightCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
      }else {
        // If the m_maxSpeed has been reached, then stop applying torque to the wheels.
        // IMPORTANT: The m_maxSpeed variable should be considered as an approximation; the speed of the car
        // could be a bit higher than expected.
        m_frontLeftCollider.motorTorque = 0;
        m_frontRightCollider.motorTorque = 0;
        m_rearLeftCollider.motorTorque = 0;
        m_rearRightCollider.motorTorque = 0;
      }
    }
  }//go forward

  // This method apply negative torque to the wheels in order to go backwards.
  private void GoReverse(){
    //If the forces aplied to the rigidbody in the 'x' asis are greater than
    //3f, it means that the car is losing traction, then the car will start emitting particle systems.
    if(Mathf.Abs(m_localVelocityX) > 2.5f){
      m_isDrifting = true;
      DriftVFX();
    }else{
      m_isDrifting = false;
      DriftVFX();
    }
    // The following part sets the throttle power to -1 smoothly.
    m_throttleAxis = m_throttleAxis - (Time.deltaTime * 3f);
    if(m_throttleAxis < -1f){
      m_throttleAxis = -1f;
    }
    //If the car is still going forward, then apply brakes in order to aprivate void strange
    //behaviours. If the local velocity in the 'z' axis is greater than 1f, then it
    //is safe to apply negative torque to go reverse.
    if(m_localVelocityZ > 1f){
      Brakes();
    }else{
      if(Mathf.Abs(Mathf.RoundToInt(m_carSpeed)) < m_maxReverseSpeed){
        //Apply negative torque in all wheels to go in reverse if m_maxReverseSpeed has not been reached.
        m_frontLeftCollider.brakeTorque = 0;
        m_frontLeftCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
        m_frontRightCollider.brakeTorque = 0;
        m_frontRightCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
        m_rearLeftCollider.brakeTorque = 0;
        m_rearLeftCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
        m_rearRightCollider.brakeTorque = 0;
        m_rearRightCollider.motorTorque = (m_accelerationMultiplier * 50f) * m_throttleAxis;
      }else {
        //If the m_maxReverseSpeed has been reached, then stop applying torque to the wheels.
        // IMPORTANT: The m_maxReverseSpeed variable should be considered as an approximation; the speed of the car
        // could be a bit higher than expected.
        m_frontLeftCollider.motorTorque = 0;
        m_frontRightCollider.motorTorque = 0;
        m_rearLeftCollider.motorTorque = 0;
        m_rearRightCollider.motorTorque = 0;
      }
    }
  }//go reverse

  //The following function set the motor torque to 0 (in case the user is not pressing either W or S).
  private void ThrottleOff(){
    m_frontLeftCollider.motorTorque = 0;
    m_frontRightCollider.motorTorque = 0;
    m_rearLeftCollider.motorTorque = 0;
    m_rearRightCollider.motorTorque = 0;
  }//throttle off

  // The following method decelerates the speed of the car according to the m_decelerationMultiplier variable, where
  // 1 is the slowest and 10 is the fastest deceleration. This method is called by the function InvokeRepeating,
  // usually every 0.1f when the user is not pressing W (throttle), S (reverse) or Space bar (handbrake).
  private void DecelerateCar(){
    if(Mathf.Abs(m_localVelocityX) > 2.5f){
      m_isDrifting = true;
      DriftVFX();
    }else{
      m_isDrifting = false;
      DriftVFX();
    }
    // The following part resets the throttle power to 0 smoothly.
    if(m_throttleAxis != 0f){
      if(m_throttleAxis > 0f){
        m_throttleAxis = m_throttleAxis - (Time.deltaTime * 10f);
      }else if(m_throttleAxis < 0f){
          m_throttleAxis = m_throttleAxis + (Time.deltaTime * 10f);
      }
      if(Mathf.Abs(m_throttleAxis) < 0.15f){
        m_throttleAxis = 0f;
      }
    }
    m_carRigidbody.velocity = m_carRigidbody.velocity * (1f / (1f + (0.025f * m_decelerationMultiplier)));
    // Since we want to decelerate the car, we are going to remove the torque from the wheels of the car.
    m_frontLeftCollider.motorTorque = 0;
    m_frontRightCollider.motorTorque = 0;
    m_rearLeftCollider.motorTorque = 0;
    m_rearRightCollider.motorTorque = 0;
    // If the magnitude of the car's velocity is less than 0.25f (very slow velocity), then stop the car completely and
    // also cancel the invoke of this method.
    if(m_carRigidbody.velocity.magnitude < 0.25f){
      m_carRigidbody.velocity = Vector3.zero;
      CancelInvoke("DecelerateCar");
    }
  }//decelerate car

  // This function applies brake torque to the wheels according to the brake force given by the user.
  private void Brakes(){
    m_frontLeftCollider.brakeTorque = m_brakeForce;
    m_frontRightCollider.brakeTorque = m_brakeForce;
    m_rearLeftCollider.brakeTorque = m_brakeForce;
    m_rearRightCollider.brakeTorque = m_brakeForce;
  }//brakes

  // This function is used to make the car lose traction. By using this, the car will start drifting. The amount of traction lost
  // will depend on the m_handbrakeDriftMultiplier variable. If this value is small, then the car will not drift too much, but if
  // it is high, then you could make the car to feel like going on ice.
  private void Handbrake(){
    CancelInvoke("RecoverTraction");
    // We are going to start losing traction smoothly, there is were our 'm_driftingAxis' variable takes
    // place. This variable will start from 0 and will reach a top value of 1, which means that the maximum
    // drifting value has been reached. It will increase smoothly by using the variable Time.deltaTime.
    m_driftingAxis = m_driftingAxis + (Time.deltaTime);
    float secureStartingPoint = m_driftingAxis * m_FLWextremumSlip * m_handbrakeDriftMultiplier;

    if(secureStartingPoint < m_FLWextremumSlip){
      m_driftingAxis = m_FLWextremumSlip / (m_FLWextremumSlip * m_handbrakeDriftMultiplier);
    }
    if(m_driftingAxis > 1f){
      m_driftingAxis = 1f;
    }
    //If the forces aplied to the rigidbody in the 'x' asis are greater than
    //3f, it means that the car lost its traction, then the car will start emitting particle systems.
    if(Mathf.Abs(m_localVelocityX) > 2.5f){
      m_isDrifting = true;
    }else{
      m_isDrifting = false;
    }
    //If the 'm_driftingAxis' value is not 1f, it means that the wheels have not reach their maximum drifting
    //value, so, we are going to continue increasing the sideways friction of the wheels until m_driftingAxis
    // = 1f.
    if(m_driftingAxis < 1f){
      m_FLwheelFriction.extremumSlip = m_FLWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_frontLeftCollider.sidewaysFriction = m_FLwheelFriction;

      m_FRwheelFriction.extremumSlip = FRWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_frontRightCollider.sidewaysFriction = m_FRwheelFriction;

      m_RLwheelFriction.extremumSlip = m_RLWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_rearLeftCollider.sidewaysFriction = m_RLwheelFriction;

      m_RRwheelFriction.extremumSlip = m_RRWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_rearRightCollider.sidewaysFriction = m_RRwheelFriction;
    }

    // Whenever the player uses the handbrake, it means that the wheels are locked, so we set 'm_isTractionLocked = true'
    // and, as a consequense, the car starts to emit trails to simulate the wheel skids.
    m_isTractionLocked = true;
    DriftVFX();

  }//handbrake

  // This function is used to emit both the particle systems of the tires' smoke and the trail renderers of the tire skids
  // depending on the value of the bool variables 'm_isDrifting' and 'm_isTractionLocked'.
  private void DriftVFX(){

    if(m_useEffects){
      try{
        if(m_isDrifting){
          m_SmokeRLW.Play();
          m_SmokeRRW.Play();
        }else if(!m_isDrifting){
          m_SmokeRLW.Stop();
          m_SmokeRRW.Stop();
        }
      }catch(Exception ex){
        Debug.LogWarning(ex);
      }

      try{
        if((m_isTractionLocked || Mathf.Abs(m_localVelocityX) > 5f) && Mathf.Abs(m_carSpeed) > 12f){
          m_SkidRLW.emitting = true;
          m_SkidRRW.emitting = true;
        }else {
          m_SkidRLW.emitting = false;
          m_SkidRRW.emitting = false;
        }
      }catch(Exception ex){
        Debug.LogWarning(ex);
      }
    }else if(!m_useEffects){
      if(m_SmokeRLW != null){
        m_SmokeRLW.Stop();
      }
      if(m_SmokeRRW != null){
        m_SmokeRRW.Stop();
      }
      if(m_SkidRLW != null){
        m_SkidRLW.emitting = false;
      }
      if(m_SkidRRW != null){
        m_SkidRRW.emitting = false;
      }
    }

  }//drift vfx

  // This function is used to recover the traction of the car when the user has stopped using the car's handbrake.
  private void RecoverTraction(){
    m_isTractionLocked = false;
    m_driftingAxis = m_driftingAxis - (Time.deltaTime / 1.5f);
    if(m_driftingAxis < 0f){
      m_driftingAxis = 0f;
    }

    //If the 'm_driftingAxis' value is not 0f, it means that the wheels have not recovered their traction.
    //We are going to continue decreasing the sideways friction of the wheels until we reach the initial
    // car's grip.
    if(m_FLwheelFriction.extremumSlip > m_FLWextremumSlip){
      m_FLwheelFriction.extremumSlip = m_FLWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_frontLeftCollider.sidewaysFriction = m_FLwheelFriction;

      m_FRwheelFriction.extremumSlip = FRWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_frontRightCollider.sidewaysFriction = m_FRwheelFriction;

      m_RLwheelFriction.extremumSlip = m_RLWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_rearLeftCollider.sidewaysFriction = m_RLwheelFriction;

      m_RRwheelFriction.extremumSlip = m_RRWextremumSlip * m_handbrakeDriftMultiplier * m_driftingAxis;
      m_rearRightCollider.sidewaysFriction = m_RRwheelFriction;

      Invoke("RecoverTraction", Time.deltaTime);

    }else if (m_FLwheelFriction.extremumSlip < m_FLWextremumSlip){
      m_FLwheelFriction.extremumSlip = m_FLWextremumSlip;
      m_frontLeftCollider.sidewaysFriction = m_FLwheelFriction;

      m_FRwheelFriction.extremumSlip = FRWextremumSlip;
      m_frontRightCollider.sidewaysFriction = m_FRwheelFriction;

      m_RLwheelFriction.extremumSlip = m_RLWextremumSlip;
      m_rearLeftCollider.sidewaysFriction = m_RLwheelFriction;

      m_RRwheelFriction.extremumSlip = m_RRWextremumSlip;
      m_rearRightCollider.sidewaysFriction = m_RRwheelFriction;

      m_driftingAxis = 0f;
    }
  }//recover traction

}//class
