using Silk.NET.Maths;
using Silk.NET.OpenGL;
using System.Globalization;

namespace Lab4_1
{
    internal class ObjResourceReader
    {
        // resourceName: pl. "teapot.obj" vagy "chair.obj" (a Resources mappabol)
        public static unsafe GlObject CreateObjectWithColor(GL Gl, string resourceName, float[] faceColor)
        {
            uint vao = Gl.GenVertexArray();
            Gl.BindVertexArray(vao);

            List<float[]> objVertices;
            List<float[]> objNormals;
            List<int[]> objFaces;
            List<int[]> objFaceNormals;

            ReadObjData(resourceName, out objVertices, out objNormals, out objFaces, out objFaceNormals);

            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            List<uint> glIndices = new List<uint>();

            CreateGlArraysFromObjArrays(faceColor, objVertices, objNormals, objFaces, objFaceNormals, glVertices, glColors, glIndices);

            return CreateOpenGlObject(Gl, vao, glVertices, glColors, glIndices);
        }

        private static unsafe GlObject CreateOpenGlObject(GL Gl, uint vao, List<float> glVertices, List<float> glColors, List<uint> glIndices)
        {
            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (3 * sizeof(float));
            uint vertexSize = offsetNormal + (3 * sizeof(float));

            uint vertices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glVertices.ToArray().AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            Gl.EnableVertexAttribArray(0);

            Gl.EnableVertexAttribArray(2);
            Gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetNormal);

            uint colors = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glColors.ToArray().AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            Gl.EnableVertexAttribArray(1);

            uint indices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)glIndices.ToArray().AsSpan(), GLEnum.StaticDraw);

            // release array buffer
            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);
            uint indexArrayLength = (uint)glIndices.Count;

            return new GlObject(vao, vertices, colors, indices, indexArrayLength, Gl);
        }

        private static unsafe void CreateGlArraysFromObjArrays(float[] faceColor, List<float[]> objVertices, List<float[]> objNormals,
            List<int[]> objFaces, List<int[]> objFaceNormals, List<float> glVertices, List<float> glColors, List<uint> glIndices)
        {
            Dictionary<string, int> glVertexIndices = new Dictionary<string, int>();

            for (int f = 0; f < objFaces.Count; ++f)
            {
                var objFace = objFaces[f];
                var objFaceNormal = objFaceNormals[f];

                var aObjVertex = objVertices[objFace[0] - 1];
                var a = new Vector3D<float>(aObjVertex[0], aObjVertex[1], aObjVertex[2]);
                var bObjVertex = objVertices[objFace[1] - 1];
                var b = new Vector3D<float>(bObjVertex[0], bObjVertex[1], bObjVertex[2]);
                var cObjVertex = objVertices[objFace[2] - 1];
                var c = new Vector3D<float>(cObjVertex[0], cObjVertex[1], cObjVertex[2]);

                // ez a szeminariumi normalis, csak akkor hasznaljuk, ha a fajlban nincs megadva
                var normal = Vector3D.Normalize(Vector3D.Cross(b - a, c - a));

                // process 3 vertices
                for (int i = 0; i < objFace.Length; ++i)
                {
                    var objVertex = objVertices[objFace[i] - 1];

                    // create gl description of vertex
                    List<float> glVertex = new List<float>();
                    glVertex.AddRange(objVertex);

                    if (objFaceNormal[i] > 0)
                    {
                        // a lap megadta a normalist (v//vn vagy v/vt/vn) -> azt hasznaljuk
                        glVertex.AddRange(objNormals[objFaceNormal[i] - 1]);
                    }
                    else
                    {
                        // nincs megadva -> marad a szeminariumi szamolt normalis
                        glVertex.Add(normal.X);
                        glVertex.Add(normal.Y);
                        glVertex.Add(normal.Z);
                    }

                    // check if vertex exists
                    var glVertexStringKey = string.Join(" ", glVertex);
                    if (!glVertexIndices.ContainsKey(glVertexStringKey))
                    {
                        glVertices.AddRange(glVertex);
                        glColors.AddRange(faceColor);
                        glVertexIndices.Add(glVertexStringKey, glVertexIndices.Count);
                    }

                    // add vertex to triangle indices
                    glIndices.Add((uint)glVertexIndices[glVertexStringKey]);
                }
            }
        }

        private static unsafe void ReadObjData(string resourceName, out List<float[]> objVertices, out List<float[]> objNormals,
            out List<int[]> objFaces, out List<int[]> objFaceNormals)
        {
            objVertices = new List<float[]>();
            objNormals = new List<float[]>();
            objFaces = new List<int[]>();
            objFaceNormals = new List<int[]>();

            using (Stream objStream = typeof(ObjResourceReader).Assembly.GetManifestResourceStream("Lab4_1.Resources." + resourceName))
            using (StreamReader objReader = new StreamReader(objStream))
            {
                while (!objReader.EndOfStream)
                {
                    var line = objReader.ReadLine();

                    if (String.IsNullOrWhiteSpace(line) || line.Trim().StartsWith("#"))
                        continue;

                    // tobb szokoz is lehet a reszek kozott, ezert RemoveEmptyEntries
                    var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var lineClassifier = parts[0];
                    var lineData = parts.Skip(1).ToArray();

                    switch (lineClassifier)
                    {
                        case "v":
                            float[] vertex = new float[3];
                            for (int i = 0; i < vertex.Length; ++i)
                                vertex[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objVertices.Add(vertex);
                            break;
                        case "vn":
                            float[] normal = new float[3];
                            for (int i = 0; i < normal.Length; ++i)
                                normal[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objNormals.Add(normal);
                            break;
                        case "f":
                            // egy csucs lehet: v, v/vt, v//vn vagy v/vt/vn
                            int[] vertexIndices = new int[lineData.Length];
                            int[] normalIndices = new int[lineData.Length];
                            for (int i = 0; i < lineData.Length; ++i)
                            {
                                var indices = lineData[i].Split('/');
                                vertexIndices[i] = int.Parse(indices[0]);

                                // 0 jelenti, hogy nincs normalis megadva
                                if (indices.Length >= 3 && indices[2] != "")
                                    normalIndices[i] = int.Parse(indices[2]);
                                else
                                    normalIndices[i] = 0;
                            }

                            // ha negyszog vagy sokszog, haromszogekre bontjuk (legyezo: 0,1,2 / 0,2,3 / ...)
                            for (int i = 2; i < lineData.Length; ++i)
                            {
                                objFaces.Add(new int[] { vertexIndices[0], vertexIndices[i - 1], vertexIndices[i] });
                                objFaceNormals.Add(new int[] { normalIndices[0], normalIndices[i - 1], normalIndices[i] });
                            }
                            break;
                    }
                }
            }
        }
    }
}
