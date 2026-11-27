using UnityEngine;

public class ChoixDecor : MonoBehaviour
{
    public GameObject[] decors; // prefabs crees par Tools/Préparer les décors
    public Transform centre;    // le XR Origin : le centre du decor et son sol sont places dessus
    public int choix = 0;
    public AmbianceDecor ambiance; // ciel, lumiere, brouillard et post-process de chaque decor

    GameObject[] instances;
    bool dejaChoisi = false;

    void Awake()
    {
        // dans Awake pour que le menu connaisse le bon choix dans son Start
        choix = PlayerPrefs.GetInt("decor", choix);
        if (choix < 0 || choix >= decors.Length) choix = 0;
    }

    void Start()
    {
        // on cree tous les decors une fois, et on en affiche un seul : changer de decor est instantane
        instances = new GameObject[decors.Length];
        Quaternion rotation = Quaternion.Euler(0f, centre.eulerAngles.y, 0f);

        for (int i = 0; i < decors.Length; i++)
        {
            instances[i] = Instantiate(decors[i], centre.position, rotation, transform);
            instances[i].SetActive(false);
        }

        Choisir(choix);
    }

    public void Choisir(int index)
    {
        if (instances == null || instances.Length == 0) return;
        if (index < 0 || index >= instances.Length) index = 0;

        for (int i = 0; i < instances.Length; i++)
            instances[i].SetActive(i == index);

        choix = index;

        // au lancement l'ambiance est mise d'un coup, ensuite elle passe en fondu
        if (ambiance != null) ambiance.Appliquer(index, !dejaChoisi);
        dejaChoisi = true;

        PlayerPrefs.SetInt("decor", index);
        PlayerPrefs.Save();
    }
}
