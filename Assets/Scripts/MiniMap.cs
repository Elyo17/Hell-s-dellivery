using UnityEngine;

public class MiniMap : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private bool rotateWithTarget = true;
    [SerializeField] private float height = 100f;

    [Header("Icône du joueur")]
    [SerializeField] private Transform playerIcon; //Ceci c'est le spriteRenderer de la flèche
    [SerializeField] private float iconHeight = 95f; //Permet de dire qu'on met la flèche au dessus de la ligne GPS(90), et sous la caméra(100)
    [SerializeField] private float iconScreenSize = 0.12f; //Ceci est la taille de la flèche en fraction de la hauteur de la minimap

    private Camera cam;

    void Awake() => cam = GetComponent<Camera>();

    public void SetTarget(Transform newTarget, float zoom)
    {
        target = newTarget;
        cam.orthographicSize = zoom; // ex: 40 en voiture, 20 à pied
    }

    void LateUpdate()
    {
        if (target == null)
        {
            if(playerIcon != null) playerIcon.gameObject.SetActive(false);
            return;
        }

        //Ca c'est pour la caméra
        Vector3 pos = target.position;
        pos.y = height;
        transform.position = pos;

        if (rotateWithTarget)
            transform.rotation = Quaternion.Euler(90f, target.eulerAngles.y, 0f);

        //Pour l'icône on va la posé à plat au-dessus de la cible
        if (playerIcon != null) 
        {
            playerIcon.gameObject.SetActive(true);
            playerIcon.position = new Vector3(target.position.x, iconHeight, target.position.z);
            playerIcon.rotation = Quaternion.Euler(90f, target.eulerAngles.y, 0f);


            //Ceci est la taille constante de l'écran, quel que soit le zoom qu'on ai en voiture ou à pieds
            float size = cam.orthographicSize * 2f * iconScreenSize;
            playerIcon.localScale = Vector3.one * size;
        }
    }
}