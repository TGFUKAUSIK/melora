using System;
using System.Numerics;

namespace Melora.Rendering.Live;

public struct Float4x4
{
	public Vector4 C0;

	public Vector4 C1;

	public Vector4 C2;

	public Vector4 C3;

	public static Float4x4 Identity => new Float4x4(Vector4.UnitX, Vector4.UnitY, Vector4.UnitZ, Vector4.UnitW);

	public Float4x4(Vector4 c0, Vector4 c1, Vector4 c2, Vector4 c3)
	{
		C0 = c0;
		C1 = c1;
		C2 = c2;
		C3 = c3;
	}

	public static Float4x4 operator *(Float4x4 a, Float4x4 b)
	{
		return new Float4x4(a * b.C0, a * b.C1, a * b.C2, a * b.C3);
	}

	public static Vector4 operator *(Float4x4 m, Vector4 v)
	{
		return m.C0 * v.X + m.C1 * v.Y + m.C2 * v.Z + m.C3 * v.W;
	}

	public static Float4x4 Translation(Vector3 t)
	{
		return new Float4x4(Vector4.UnitX, Vector4.UnitY, Vector4.UnitZ, new Vector4(t, 1f));
	}

	public static Float4x4 Scale(float s)
	{
		return Scale(new Vector3(s));
	}

	public static Float4x4 Scale(Vector3 s)
	{
		return new Float4x4(new Vector4(s.X, 0f, 0f, 0f), new Vector4(0f, s.Y, 0f, 0f), new Vector4(0f, 0f, s.Z, 0f), Vector4.UnitW);
	}

	public static Float4x4 Rotation(float angle, Vector3 axis)
	{
		return Rotation(Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), angle));
	}

	public static Float4x4 Rotation(Quaternion q)
	{
		Matrix4x4 matrix4x = Matrix4x4.CreateFromQuaternion(q);
		return new Float4x4(new Vector4(matrix4x.M11, matrix4x.M12, matrix4x.M13, matrix4x.M14), new Vector4(matrix4x.M21, matrix4x.M22, matrix4x.M23, matrix4x.M24), new Vector4(matrix4x.M31, matrix4x.M32, matrix4x.M33, matrix4x.M34), new Vector4(matrix4x.M41, matrix4x.M42, matrix4x.M43, matrix4x.M44));
	}

	public static Float4x4 Perspective(float fovy, float aspect, float near, float far)
	{
		float num = 1f / MathF.Tan(fovy * 0.5f);
		float x = num / aspect;
		float num2 = far / (near - far);
		return new Float4x4(new Vector4(x, 0f, 0f, 0f), new Vector4(0f, num, 0f, 0f), new Vector4(0f, 0f, num2, -1f), new Vector4(0f, 0f, num2 * near, 0f));
	}

	public static Float4x4 LookAt(Vector3 eye, Vector3 centre, Vector3 up)
	{
		Vector3 vector = Vector3.Normalize(centre - eye);
		Vector3 vector2 = Vector3.Normalize(Vector3.Cross(vector, up));
		Vector3 vector3 = Vector3.Cross(vector2, vector);
		return new Float4x4(new Vector4(vector2.X, vector3.X, 0f - vector.X, 0f), new Vector4(vector2.Y, vector3.Y, 0f - vector.Y, 0f), new Vector4(vector2.Z, vector3.Z, 0f - vector.Z, 0f), new Vector4(0f - Vector3.Dot(vector2, eye), 0f - Vector3.Dot(vector3, eye), Vector3.Dot(vector, eye), 1f));
	}
}
