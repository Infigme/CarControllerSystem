using UnityEngine;

public class CamHandler : MonoBehaviour
{
	private Transform m_target, m_car;
	[SerializeField][Range(1, 15)]private float m_followSpeed = 8f;
	[SerializeField][Range(1, 10)]private float m_lookSpeed = 5f;

	private Camera m_camera;

	private void Awake()
	{
		m_camera = Camera.main;
		m_car= FindObjectOfType<CarController>().transform;
	}//awake

	private void Start()
	{
		m_target = m_car;
	}//start

	private void Update()
	{
		m_camera.fieldOfView = Mathf.Lerp(m_camera.fieldOfView, 70f, 2f * Time.deltaTime);
	}//update

	private void FixedUpdate()
	{
		//Look at target
		Vector3 _lookDirection = (new Vector3(m_target.position.x, m_target.position.y, m_target.position.z)) - m_camera.transform.position;
		Quaternion _rot = Quaternion.LookRotation(_lookDirection, Vector3.up);
		m_camera.transform.rotation = Quaternion.Slerp(m_camera.transform.rotation, _rot, m_lookSpeed * Time.deltaTime);

		//Move to car
		transform.position = Vector3.Lerp(transform.position, m_target.position, m_followSpeed * Time.deltaTime);

	}//fixedupdate

}//class
