using Silk.NET.OpenGL;

namespace Lab3_1
{
    internal class ModelObjectDescriptor:IDisposable
    {
        private bool disposedValue;

        public uint Vao { get; private set; }
        public uint Vertices { get; private set; }
        public uint Colors { get; private set; }
        public uint Indices { get; private set; }
        public uint IndexArrayLength { get; private set; }

        private GL Gl;

        // egy deszka: teglalap az X-Y sikban
        // normalTiltAngle: mennyire dol kifele a normalis a szeleken (0 = meroleges a lapra)
        public unsafe static ModelObjectDescriptor CreateRectangle(GL Gl, float width, float height, double normalTiltAngle)
        {
            uint vao = Gl.GenVertexArray();
            Gl.BindVertexArray(vao);

            float halfWidth = width / 2;
            float halfHeight = height / 2;

            // a normalis x es z resze (y = 0, mert a deszka all)
            float normalX = (float)Math.Sin(normalTiltAngle);
            float normalZ = (float)Math.Cos(normalTiltAngle);

            // counter clockwise is front facing
            // x, y, z, normalis x, y, z
            float[] vertexArray = new float[] {
                -halfWidth, halfHeight, 0f,    -normalX, 0f, normalZ,   // bal fent
                -halfWidth, -halfHeight, 0f,   -normalX, 0f, normalZ,   // bal lent
                halfWidth, -halfHeight, 0f,     normalX, 0f, normalZ,   // jobb lent
                halfWidth, halfHeight, 0f,      normalX, 0f, normalZ,   // jobb fent
            };

            // fa szin
            float[] colorArray = new float[] {
                0.8f, 0.55f, 0.3f, 1.0f,
                0.8f, 0.55f, 0.3f, 1.0f,
                0.8f, 0.55f, 0.3f, 1.0f,
                0.8f, 0.55f, 0.3f, 1.0f,
            };

            // 2 haromszog
            uint[] indexArray = new uint[] {
                0, 1, 2,
                0, 2, 3
            };

            uint vertices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)vertexArray.AsSpan(), GLEnum.StaticDraw);
            // 0 is position
            // 2 is normals
            uint offsetPos = 0;
            uint offsetNormals = offsetPos + 3 * sizeof(float);
            uint vertexSize = offsetNormals + 3 * sizeof(float);
            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, true, vertexSize, (void*)offsetNormals);
            Gl.EnableVertexAttribArray(2);
            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            uint colors = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)colorArray.AsSpan(), GLEnum.StaticDraw);
            // 1 is color
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            Gl.EnableVertexAttribArray(1);
            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            uint indices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)indexArray.AsSpan(), GLEnum.StaticDraw);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);

            return new ModelObjectDescriptor() {Vao= vao, Vertices = vertices, Colors = colors, Indices = indices, IndexArrayLength = (uint)indexArray.Length, Gl = Gl};
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    // TODO: dispose managed state (managed objects)
                }

                // always unbound the vertex buffer first, so no halfway results are displayed by accident
                Gl.DeleteBuffer(Vertices);
                Gl.DeleteBuffer(Colors);
                Gl.DeleteBuffer(Indices);
                Gl.DeleteVertexArray(Vao);

                disposedValue = true;
            }
        }

        ~ModelObjectDescriptor()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: false);
        }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
