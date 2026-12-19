using System.Collections.Generic;
using UnityEngine;

// Solo para el editor (el objeto va con tag EditorOnly, no entra en la build):
// lista del greybox del Nivel 2 que se apagó con Degelo → Apagar greybox bajo el escenario del Nivel 2.
public class GreyboxList : MonoBehaviour
{
    public List<GameObject> items = new List<GameObject>();
}
