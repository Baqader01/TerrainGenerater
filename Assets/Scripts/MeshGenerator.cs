using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class MeshGenerator : MonoBehaviour
{
    Mesh mesh;

    Vector3[] vertices;
    int[] indices;

    void Start()
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;

        CreateShape(new Vector3(5, 0, 0)); 

        UpdateMesh();
    }

    void CreateShape(Vector3 position)
    {
        vertices = new Vector3[]
        {
        // front
        new Vector3(0, 0, 0) + position,
        new Vector3(1, 0, 0) + position,
        new Vector3(1, 1, 0) + position,
        new Vector3(0, 1, 0) + position,

        // top
        new Vector3(0, 1, 0) + position,
        new Vector3(1, 1, 0) + position,
        new Vector3(1, 1, 1) + position,
        new Vector3(0, 1, 1) + position,

        // right 
        new Vector3(0, 0, 0) + position,
        new Vector3(0, 0, 1) + position,
        new Vector3(0, 1, 1) + position,
        new Vector3(0, 1, 0) + position,

        // back
        new Vector3(0, 0, 1) + position,
        new Vector3(1, 0, 1) + position,
        new Vector3(1, 1, 1) + position,
        new Vector3(0, 1, 1) + position,

        // left
        new Vector3(1, 0, 0) + position,
        new Vector3(1, 0, 1) + position,
        new Vector3(1, 1, 1) + position,
        new Vector3(1, 1, 0) + position,

        // bottom
        new Vector3(0, 0, 0) + position,
        new Vector3(1, 0, 0) + position,
        new Vector3(1, 0, 1) + position,
        new Vector3(0, 0, 1) + position,
        };

        indices = new int[]
        {
            // front 
            0, 2, 1,
            0, 3, 2,

            //top
            4, 6, 5,
            4, 7, 6,

            //right
            8, 10, 9,
            8, 11, 10,

            //back
            12, 14, 13,
            12, 15, 14,

            //left
            16, 18, 17,
            16, 19, 18,

            //bottom
            20, 22, 21,
            20, 23, 22
        };
    }

    void UpdateMesh()
    {
        mesh.Clear();

        mesh.vertices = vertices;
        mesh.triangles = indices;
    }
}
