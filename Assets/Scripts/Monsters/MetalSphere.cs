using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using System.Collections;

public class MetalSphere : MonoBehaviour
{
    [SerializeField] AnimationCurve animCurve;
    [SerializeField] GameObject normalSphere;
    [SerializeField] GameObject attackSphere;
    [SerializeField] GameObject ray1;


    [SerializeField] GameObject halo;
    [SerializeField] AudioSource audioSource;

    public UnityEvent onEnter;
    public UnityEvent onExit;

    private float YStart;

    private Camera cam;
    bool isStanding = false;
    bool isAttacking = false;

    bool hasAttacked = false;

    float offsetTime;
    void Start()
    {
        YStart = transform.position.y;
        cam = Camera.main;
    }

    void Update()
    {
        if (!isStanding)
        {
            // Le temps divisé par deux car les mouvements sont trop rapide
            float t = Mathf.PingPong((Time.time - offsetTime) / 2, 1);

            // Diviser par deux car sinon la sphère monte trop haut / descend trop bas
            float offset = animCurve.Evaluate(t) / 2;
            Vector3 pos = transform.position;
            pos.y = YStart + offset;
            pos.x -= Time.deltaTime;
            transform.position = pos;

        }

        else if (isAttacking)
        {
            if (hasAttacked)
            {
                ray1.transform.Rotate(0, 0, 360 * Time.deltaTime);
            }

            else
            {
                Vector3 direction = cam.transform.position - transform.position;
                Quaternion target = Quaternion.LookRotation(direction);
                transform.rotation = target;
                halo.transform.localScale += Vector3.one * Time.deltaTime;
                halo.transform.Rotate(0, 0, -180 * Time.deltaTime);
            }
        }

        if (isStanding)
        {

            /*
            C'est pour faire en sorte que l'animation se rejoue correctement
            quand le joueur sort de la zone de trigger de la sphère.
            En gros on stocke le temps passé quand l'animation n'est pas joué
            puis on le soustrait au temps global du jeu pour revenir au bon point de la courbe d'animation
            */
            offsetTime += Time.deltaTime;


            if ((cam.transform.position - transform.position).sqrMagnitude < 50 && !isAttacking)
            {
                isAttacking = true;
                normalSphere.SetActive(false);
                attackSphere.SetActive(true);
                StartCoroutine(AttackMode());
            }

        }

    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            audioSource.Pause();
            isStanding = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && !isAttacking)
        {
            audioSource.Play();
            isStanding = false;
        }
    }

    private IEnumerator AttackMode()
    {
        yield return new WaitForSeconds(5f);
        ray1.SetActive(true);
        hasAttacked = true;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 250))
        {
            if (hit.collider.CompareTag("Player"))
            {
                print("C'est un joueur !!!!!");
            }
            else
            {
                print("C'est un décor !!!!!!!!!!!!!!!!!!");
            }

            ray1.transform.localScale = new Vector3(1, 1, (hit.point - transform.position).magnitude / 0.2f);
        }

        else
        {
            print("Ptit flop");
        }
    }
}
