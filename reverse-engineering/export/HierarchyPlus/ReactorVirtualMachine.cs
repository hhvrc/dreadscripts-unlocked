using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

internal class ReactorVirtualMachine
{
	[StructLayout(LayoutKind.Explicit)]
	public struct Int32Union
	{
		[FieldOffset(0)]
		public byte asByte;

		[FieldOffset(0)]
		public sbyte asSByte;

		[FieldOffset(0)]
		public ushort asUInt16;

		[FieldOffset(0)]
		public short asInt16;

		[FieldOffset(0)]
		public uint asUInt32;

		[FieldOffset(0)]
		public int asInt32;
	}

	private class Int32Value : NumericValue
	{
		public Int32Union bits;

		public PrimitiveType primitiveType;

		internal override void Assign(StackValue instance)
		{
			bits = ((Int32Value)instance).bits;
			primitiveType = ((Int32Value)instance).primitiveType;
		}

		internal override void StoreIndirect(StackValue i)
		{
			Assign(i);
		}

		public Int32Value(bool acceptconfig)
		{
			kind = (StackValueKind)1;
			if (acceptconfig)
			{
				bits.asInt32 = 1;
			}
			else
			{
				bits.asInt32 = 0;
			}
			primitiveType = (PrimitiveType)11;
		}

		public Int32Value(Int32Value setup)
		{
			kind = setup.kind;
			bits.asInt32 = setup.bits.asInt32;
			primitiveType = setup.primitiveType;
		}

		public override NumericValue Clone()
		{
			return new Int32Value(this);
		}

		public Int32Value(int spec)
		{
			kind = (StackValueKind)1;
			bits.asInt32 = spec;
			primitiveType = (PrimitiveType)5;
		}

		public Int32Value(uint indexOfparam)
		{
			kind = (StackValueKind)1;
			bits.asUInt32 = indexOfparam;
			primitiveType = (PrimitiveType)6;
		}

		public Int32Value(int firstY, PrimitiveType b)
		{
			kind = (StackValueKind)1;
			bits.asInt32 = firstY;
			primitiveType = b;
		}

		public Int32Value(uint indexOflast, PrimitiveType caller)
		{
			kind = (StackValueKind)1;
			bits.asUInt32 = indexOflast;
			primitiveType = caller;
		}

		public override bool IsZero()
		{
			switch (primitiveType)
			{
			default:
				return bits.asUInt32 == 0;
			case (PrimitiveType)1:
			case (PrimitiveType)3:
			case (PrimitiveType)5:
			case (PrimitiveType)7:
			case (PrimitiveType)11:
			case (PrimitiveType)15:
				return bits.asInt32 == 0;
			}
		}

		public override bool IsNonZero()
		{
			return !IsZero();
		}

		public override StackValue ConvertTo(PrimitiveType res)
		{
			return res switch
			{
				(PrimitiveType)1 => ToSByte(),
				(PrimitiveType)2 => ToByte(),
				(PrimitiveType)3 => ToInt16(),
				(PrimitiveType)4 => ToUInt16(),
				(PrimitiveType)5 => ToInt32(),
				(PrimitiveType)6 => ToUInt32(),
				(PrimitiveType)11 => ToBoolean(),
				(PrimitiveType)15 => ToChar(),
				(PrimitiveType)16 => Clone(),
				_ => throw new Exception(((VMMessage)4/*cast due to .constrained prefix*/).ToString()),
			};
		}

		internal override object ToObject(Type v)
		{
			if (v != null && v.IsByRef)
			{
				v = v.GetElementType();
			}
			if (v == null || v == typeof(object))
			{
				return primitiveType switch
				{
					(PrimitiveType)1 => bits.asSByte,
					(PrimitiveType)2 => bits.asByte,
					(PrimitiveType)3 => bits.asInt16,
					(PrimitiveType)4 => bits.asUInt16,
					(PrimitiveType)5 => bits.asInt32,
					(PrimitiveType)6 => bits.asUInt32,
					(PrimitiveType)7 => (long)bits.asInt32,
					(PrimitiveType)8 => (ulong)bits.asUInt32,
					(PrimitiveType)11 => IsNonZero(),
					(PrimitiveType)15 => (char)bits.asInt32,
					_ => bits.asInt32,
				};
			}
			if (v == typeof(int))
			{
				return bits.asInt32;
			}
			if (!(v == typeof(uint)))
			{
				if (!(v == typeof(short)))
				{
					if (v == typeof(ushort))
					{
						return bits.asUInt16;
					}
					if (v == typeof(byte))
					{
						return bits.asByte;
					}
					if (!(v == typeof(sbyte)))
					{
						if (!(v == typeof(bool)))
						{
							if (!(v == typeof(long)))
							{
								if (v == typeof(ulong))
								{
									return (ulong)bits.asUInt32;
								}
								if (v == typeof(char))
								{
									return (char)bits.asInt32;
								}
								if (v == typeof(IntPtr))
								{
									return new IntPtr(bits.asInt32);
								}
								if (!(v == typeof(UIntPtr)))
								{
									if (!v.IsEnum)
									{
										throw new InvalidStackOperandException();
									}
									return ToEnum(v);
								}
								return new UIntPtr(bits.asUInt32);
							}
							return (long)bits.asInt32;
						}
						return !IsZero();
					}
					return bits.asSByte;
				}
				return bits.asInt16;
			}
			return bits.asUInt32;
		}

		internal object ToEnum(Type res)
		{
			Type underlyingType = Enum.GetUnderlyingType(res);
			if (!(underlyingType == typeof(int)))
			{
				if (!(underlyingType == typeof(uint)))
				{
					if (!(underlyingType == typeof(short)))
					{
						if (!(underlyingType == typeof(ushort)))
						{
							if (!(underlyingType == typeof(byte)))
							{
								if (underlyingType == typeof(sbyte))
								{
									return Enum.ToObject(res, bits.asSByte);
								}
								if (underlyingType == typeof(long))
								{
									return Enum.ToObject(res, (long)bits.asInt32);
								}
								if (!(underlyingType == typeof(ulong)))
								{
									if (!(underlyingType == typeof(char)))
									{
										return Enum.ToObject(res, bits.asInt32);
									}
									return Enum.ToObject(res, (ushort)bits.asInt32);
								}
								return Enum.ToObject(res, (ulong)bits.asUInt32);
							}
							return Enum.ToObject(res, bits.asByte);
						}
						return Enum.ToObject(res, bits.asUInt16);
					}
					return Enum.ToObject(res, bits.asInt16);
				}
				return Enum.ToObject(res, bits.asUInt32);
			}
			return Enum.ToObject(res, bits.asInt32);
		}

		public override Int32Value ToBoolean()
		{
			return new Int32Value(IsZero() ? 0 : 1);
		}

		internal override bool IsTrue()
		{
			return IsNonZero();
		}

		public override Int32Value ToSByte()
		{
			return new Int32Value(bits.asSByte, (PrimitiveType)1);
		}

		public Int32Value ToChar()
		{
			return new Int32Value(bits.asInt32, (PrimitiveType)15);
		}

		public override Int32Value ToByte()
		{
			return new Int32Value((uint)bits.asByte, (PrimitiveType)2);
		}

		public override Int32Value ToInt16()
		{
			return new Int32Value(bits.asInt16, (PrimitiveType)3);
		}

		public override Int32Value ToUInt16()
		{
			return new Int32Value((uint)bits.asUInt16, (PrimitiveType)4);
		}

		public override Int32Value ToInt32()
		{
			return new Int32Value(bits.asInt32, (PrimitiveType)5);
		}

		public override Int32Value ToUInt32()
		{
			return new Int32Value(bits.asUInt32, (PrimitiveType)6);
		}

		public override Int64Value ToInt64()
		{
			return new Int64Value(bits.asInt32, (PrimitiveType)7);
		}

		public override Int64Value ToUInt64()
		{
			return new Int64Value((ulong)bits.asUInt32, (PrimitiveType)8);
		}

		public override Int32Value ConvI1()
		{
			return ToSByte();
		}

		public override Int32Value ConvI2()
		{
			return ToInt16();
		}

		public override Int32Value ConvI4()
		{
			return ToInt32();
		}

		public override Int64Value ConvI8()
		{
			return ToInt64();
		}

		public override Int32Value ConvU1()
		{
			return ToByte();
		}

		public override Int32Value ConvU2()
		{
			return ToUInt16();
		}

		public override Int32Value ConvU4()
		{
			return ToUInt32();
		}

		public override Int64Value ConvU8()
		{
			return ToUInt64();
		}

		public override Int32Value ConvOvfI1()
		{
			return new Int32Value(checked((sbyte)bits.asInt32), (PrimitiveType)1);
		}

		public override Int32Value ConvOvfI1Un()
		{
			return new Int32Value(checked((sbyte)bits.asUInt32), (PrimitiveType)1);
		}

		public override Int32Value ConvOvfI2()
		{
			return new Int32Value(checked((short)bits.asInt32), (PrimitiveType)3);
		}

		public override Int32Value ConvOvfI2Un()
		{
			return new Int32Value(checked((short)bits.asUInt32), (PrimitiveType)3);
		}

		public override Int32Value ConvOvfI4()
		{
			return new Int32Value(bits.asInt32, (PrimitiveType)5);
		}

		public override Int32Value ConvOvfI4Un()
		{
			return new Int32Value(checked((int)bits.asUInt32), (PrimitiveType)5);
		}

		public override Int64Value ConvOvfI8()
		{
			return new Int64Value(bits.asInt32, (PrimitiveType)7);
		}

		public override Int64Value ConvOvfI8Un()
		{
			return new Int64Value(bits.asUInt32, (PrimitiveType)7);
		}

		public override Int32Value ConvOvfU1()
		{
			return new Int32Value(checked((byte)bits.asInt32), (PrimitiveType)2);
		}

		public override Int32Value ConvOvfU1Un()
		{
			return new Int32Value(checked((byte)bits.asUInt32), (PrimitiveType)2);
		}

		public override Int32Value ConvOvfU2()
		{
			return new Int32Value(checked((ushort)bits.asInt32), (PrimitiveType)4);
		}

		public override Int32Value ConvOvfU2Un()
		{
			return new Int32Value(checked((ushort)bits.asUInt32), (PrimitiveType)4);
		}

		public override Int32Value ConvOvfU4()
		{
			return new Int32Value(checked((uint)bits.asInt32), (PrimitiveType)6);
		}

		public override Int32Value ConvOvfU4Un()
		{
			return new Int32Value(bits.asUInt32, (PrimitiveType)6);
		}

		public override Int64Value ConvOvfU8()
		{
			return new Int64Value(checked((ulong)bits.asInt32), (PrimitiveType)8);
		}

		public override Int64Value ConvOvfU8Un()
		{
			return new Int64Value((ulong)bits.asUInt32, (PrimitiveType)8);
		}

		public override FloatingPointValue ConvR4()
		{
			return new FloatingPointValue(bits.asInt32);
		}

		public override FloatingPointValue ConvR8()
		{
			return new FloatingPointValue((double)bits.asInt32);
		}

		public override FloatingPointValue ConvRUn()
		{
			return new FloatingPointValue((double)bits.asUInt32);
		}

		public override NativeIntValue ConvI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvI8().bits.asInt64);
			}
			return new NativeIntValue(ConvI4().bits.asInt32);
		}

		public override NativeIntValue ConvU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4().bits.asInt32);
		}

		public override NativeIntValue ConvOvfU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfIUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8Un().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4Un().bits.asInt32);
		}

		public override NativeIntValue ConvOvfUUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8Un().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4Un().bits.asUInt32);
		}

		public override StackValue Neg()
		{
			switch (primitiveType)
			{
			default:
				return new Int32Value((int)(0L - (long)bits.asUInt32));
			case (PrimitiveType)1:
			case (PrimitiveType)3:
			case (PrimitiveType)5:
			case (PrimitiveType)11:
			case (PrimitiveType)15:
				return new Int32Value(-bits.asInt32);
			}
		}

		public override StackValue Add(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (reference.IsInt32())
			{
				return new Int32Value(bits.asInt32 + ((Int32Value)reference).bits.asInt32);
			}
			if (!reference.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)reference).Add(this);
		}

		public override StackValue AddOvf(StackValue item)
		{
			if (item.IsManagedReference())
			{
				item = item.Dereference();
			}
			if (!item.IsInt32())
			{
				if (!item.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)item).AddOvf(this);
			}
			return new Int32Value(checked(bits.asInt32 + ((Int32Value)item).bits.asInt32));
		}

		public override StackValue AddOvfUn(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsInt32())
			{
				if (!def.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)def).AddOvfUn(this);
			}
			return new Int32Value(checked(bits.asUInt32 + ((Int32Value)def).bits.asUInt32));
		}

		public override StackValue Sub(StackValue config)
		{
			if (config.IsManagedReference())
			{
				config = config.Dereference();
			}
			if (config.IsInt32())
			{
				return new Int32Value(bits.asInt32 - ((Int32Value)config).bits.asInt32);
			}
			if (!config.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)config).SubReversed(this);
		}

		public override StackValue SubOvf(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (v.IsInt32())
			{
				return new Int32Value(checked(bits.asInt32 - ((Int32Value)v).bits.asInt32));
			}
			if (!v.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)v).SubOvfReversed(this);
		}

		public override StackValue SubOvfUn(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (!reference.IsInt32())
			{
				if (!reference.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)reference).SubOvfUnReversed(this);
			}
			return new Int32Value(checked(bits.asUInt32 - ((Int32Value)reference).bits.asUInt32));
		}

		public override StackValue Mul(StackValue value)
		{
			if (value.IsManagedReference())
			{
				value = value.Dereference();
			}
			if (value.IsInt32())
			{
				return new Int32Value(bits.asInt32 * ((Int32Value)value).bits.asInt32);
			}
			if (!value.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)value).Mul(this);
		}

		public override StackValue MulOvf(StackValue i)
		{
			if (i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (i.IsInt32())
			{
				return new Int32Value(checked(bits.asInt32 * ((Int32Value)i).bits.asInt32));
			}
			if (!i.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)i).MulOvf(this);
		}

		public override StackValue MulOvfUn(StackValue ident)
		{
			if (ident.IsManagedReference())
			{
				ident = ident.Dereference();
			}
			if (!ident.IsInt32())
			{
				if (!ident.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)ident).MulOvfUn(this);
			}
			return new Int32Value(checked(bits.asUInt32 * ((Int32Value)ident).bits.asUInt32));
		}

		public override StackValue Div(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (v.IsInt32())
			{
				return new Int32Value(bits.asInt32 / ((Int32Value)v).bits.asInt32);
			}
			if (!v.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)v).DivReversed(this);
		}

		public override StackValue DivUn(StackValue i)
		{
			if (i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (!i.IsInt32())
			{
				if (i.IsNativeInt())
				{
					return ((NativeIntValue)i).DivUnReversed(this);
				}
				throw new InvalidStackOperandException();
			}
			return new Int32Value(bits.asUInt32 / ((Int32Value)i).bits.asUInt32);
		}

		public override StackValue Rem(StackValue setup)
		{
			if (setup.IsManagedReference())
			{
				setup = setup.Dereference();
			}
			if (!setup.IsInt32())
			{
				if (!setup.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)setup).RemReversed(this);
			}
			return new Int32Value(bits.asInt32 % ((Int32Value)setup).bits.asInt32);
		}

		public override StackValue RemUn(StackValue res)
		{
			if (res.IsManagedReference())
			{
				res = res.Dereference();
			}
			if (!res.IsInt32())
			{
				if (!res.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)res).RemUnReversed(this);
			}
			return new Int32Value(bits.asUInt32 % ((Int32Value)res).bits.asUInt32);
		}

		public override StackValue And(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsInt32())
			{
				if (def.IsNativeInt())
				{
					return ((NativeIntValue)def).And(this);
				}
				throw new InvalidStackOperandException();
			}
			return new Int32Value(bits.asInt32 & ((Int32Value)def).bits.asInt32);
		}

		public override StackValue Or(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			if (instance.IsInt32())
			{
				return new Int32Value(bits.asInt32 | ((Int32Value)instance).bits.asInt32);
			}
			if (!instance.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)instance).Or(this);
		}

		public override StackValue Not()
		{
			return new Int32Value(~bits.asInt32);
		}

		public override StackValue Xor(StackValue task)
		{
			if (task.IsManagedReference())
			{
				task = task.Dereference();
			}
			if (!task.IsInt32())
			{
				if (!task.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)task).Xor(this);
			}
			return new Int32Value(bits.asInt32 ^ ((Int32Value)task).bits.asInt32);
		}

		public override StackValue Shl(StackValue spec)
		{
			if (spec.IsManagedReference())
			{
				spec = spec.Dereference();
			}
			if (spec.IsInt32())
			{
				return new Int32Value(bits.asInt32 << ((Int32Value)spec).bits.asInt32);
			}
			if (!spec.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)spec).ShlReversed(this);
		}

		public override StackValue Shr(StackValue first)
		{
			if (first.IsManagedReference())
			{
				first = first.Dereference();
			}
			if (!first.IsInt32())
			{
				if (!first.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)first).ShrReversed(this);
			}
			return new Int32Value(bits.asInt32 >> ((Int32Value)first).bits.asInt32);
		}

		public override StackValue ShrUn(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			if (init.IsInt32())
			{
				return new Int32Value(bits.asUInt32 >> ((Int32Value)init).bits.asInt32);
			}
			if (!init.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)init).ShrUnReversed(this);
		}

		public override string ToString()
		{
			switch (primitiveType)
			{
			default:
				return bits.asUInt32.ToString();
			case (PrimitiveType)1:
			case (PrimitiveType)3:
			case (PrimitiveType)5:
			case (PrimitiveType)11:
				return bits.asInt32.ToString();
			}
		}

		internal override StackValue Dereference()
		{
			return this;
		}

		internal override bool HoldsNumericValue()
		{
			return true;
		}

		internal override bool EqualTo(StackValue value)
		{
			if (!value.IsObject())
			{
				if (value.IsManagedReference())
				{
					return ((ManagedReference)value).EqualTo(this);
				}
				StackValue stackValue = value.Dereference();
				if (stackValue.HoldsNumericValue())
				{
					if (!stackValue.IsInt64())
					{
						if (!stackValue.IsInt32())
						{
							return ((NativeIntValue)stackValue).EqualTo(this);
						}
						return bits.asInt32 == ((Int32Value)stackValue).bits.asInt32;
					}
					return false;
				}
				return false;
			}
			return ((ObjectValue)value).EqualTo(this);
		}

		private static NumericValue AsNumericValue(StackValue spec)
		{
			NumericValue numericValue = spec as NumericValue;
			if (numericValue == null && spec.IsManagedReference())
			{
				numericValue = spec.Dereference() as NumericValue;
			}
			return numericValue;
		}

		internal override bool NotEqualTo(StackValue task)
		{
			if (!task.IsObject())
			{
				if (task.IsManagedReference())
				{
					return ((ManagedReference)task).NotEqualTo(this);
				}
				StackValue stackValue = task.Dereference();
				if (stackValue.HoldsNumericValue())
				{
					if (stackValue.IsInt64())
					{
						return false;
					}
					if (stackValue.IsInt32())
					{
						return bits.asUInt32 != ((Int32Value)stackValue).bits.asUInt32;
					}
					return ((NativeIntValue)stackValue).NotEqualTo(this);
				}
				return false;
			}
			return false;
		}

		public override bool GreaterOrEqual(StackValue first)
		{
			if (first.IsManagedReference())
			{
				first = first.Dereference();
			}
			if (!first.IsInt32())
			{
				if (first.IsNativeInt())
				{
					return ((NativeIntValue)first).LessOrEqual(this);
				}
				throw new InvalidStackOperandException();
			}
			return bits.asInt32 >= ((Int32Value)first).bits.asInt32;
		}

		public override bool GreaterOrEqualUn(StackValue key)
		{
			if (key.IsManagedReference())
			{
				key = key.Dereference();
			}
			if (key.IsInt32())
			{
				return bits.asUInt32 >= ((Int32Value)key).bits.asUInt32;
			}
			if (!key.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)key).LessOrEqualUn(this);
		}

		public override bool GreaterThan(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			if (!init.IsInt32())
			{
				if (init.IsNativeInt())
				{
					return ((NativeIntValue)init).LessThan(this);
				}
				throw new InvalidStackOperandException();
			}
			return bits.asInt32 > ((Int32Value)init).bits.asInt32;
		}

		public override bool GreaterThanUn(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			if (instance.IsInt32())
			{
				return bits.asUInt32 > ((Int32Value)instance).bits.asUInt32;
			}
			if (!instance.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			return ((NativeIntValue)instance).LessThanUn(this);
		}

		public override bool LessOrEqual(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (!v.IsInt32())
			{
				if (!v.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)v).GreaterOrEqual(this);
			}
			return bits.asInt32 <= ((Int32Value)v).bits.asInt32;
		}

		public override bool LessOrEqualUn(StackValue key)
		{
			if (key.IsManagedReference())
			{
				key = key.Dereference();
			}
			if (!key.IsInt32())
			{
				if (key.IsNativeInt())
				{
					return ((NativeIntValue)key).GreaterOrEqualUn(this);
				}
				throw new InvalidStackOperandException();
			}
			return bits.asUInt32 <= ((Int32Value)key).bits.asUInt32;
		}

		public override bool LessThan(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsInt32())
			{
				if (!def.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				return ((NativeIntValue)def).GreaterThan(this);
			}
			return bits.asInt32 < ((Int32Value)def).bits.asInt32;
		}

		public override bool LessThanUn(StackValue task)
		{
			if (task.IsManagedReference())
			{
				task = task.Dereference();
			}
			if (!task.IsInt32())
			{
				if (task.IsNativeInt())
				{
					return ((NativeIntValue)task).GreaterThanUn(this);
				}
				throw new InvalidStackOperandException();
			}
			return bits.asUInt32 < ((Int32Value)task).bits.asUInt32;
		}
	}

	[StructLayout(LayoutKind.Explicit)]
	private struct Int64Union
	{
		[FieldOffset(0)]
		public byte asByte;

		[FieldOffset(0)]
		public sbyte asSByte;

		[FieldOffset(0)]
		public ushort asUInt16;

		[FieldOffset(0)]
		public short asInt16;

		[FieldOffset(0)]
		public uint asUInt32;

		[FieldOffset(0)]
		public int asInt32;

		[FieldOffset(0)]
		public ulong asUInt64;

		[FieldOffset(0)]
		public long asInt64;
	}

	private class Int64Value : NumericValue
	{
		public Int64Union bits;

		public PrimitiveType primitiveType;

		internal override void Assign(StackValue instance)
		{
			bits = ((Int64Value)instance).bits;
			primitiveType = ((Int64Value)instance).primitiveType;
		}

		internal override void StoreIndirect(StackValue param)
		{
			Assign(param);
		}

		public Int64Value(long IDres)
		{
			kind = (StackValueKind)2;
			bits.asInt64 = IDres;
			primitiveType = (PrimitiveType)7;
		}

		public Int64Value(Int64Value setup)
		{
			kind = setup.kind;
			bits.asInt64 = setup.bits.asInt64;
			primitiveType = setup.primitiveType;
		}

		public override NumericValue Clone()
		{
			return new Int64Value(this);
		}

		public Int64Value(long insertINSTANCEAt, PrimitiveType second)
		{
			kind = (StackValueKind)2;
			bits.asInt64 = insertINSTANCEAt;
			primitiveType = second;
		}

		public Int64Value(ulong imin)
		{
			kind = (StackValueKind)2;
			bits.asUInt64 = imin;
			primitiveType = (PrimitiveType)8;
		}

		public Int64Value(ulong config_low, PrimitiveType connection)
		{
			kind = (StackValueKind)2;
			bits.asUInt64 = config_low;
			primitiveType = connection;
		}

		public override bool IsZero()
		{
			if (primitiveType == (PrimitiveType)7)
			{
				return bits.asInt64 == 0L;
			}
			return bits.asUInt64 == 0L;
		}

		public override bool IsNonZero()
		{
			return !IsZero();
		}

		public override StackValue ConvertTo(PrimitiveType v)
		{
			return v switch
			{
				(PrimitiveType)1 => ToSByte(),
				(PrimitiveType)2 => ToByte(),
				(PrimitiveType)3 => ToInt16(),
				(PrimitiveType)4 => ToUInt16(),
				(PrimitiveType)5 => ToInt32(),
				(PrimitiveType)6 => ToUInt32(),
				(PrimitiveType)7 => ToInt64(),
				(PrimitiveType)8 => ToUInt64(),
				(PrimitiveType)11 => ToBoolean(),
				(PrimitiveType)15 => ToChar(),
				(PrimitiveType)16 => Clone(),
				_ => throw new Exception(((VMMessage)4/*cast due to .constrained prefix*/).ToString()),
			};
		}

		internal override object ToObject(Type task)
		{
			if (task != null && task.IsByRef)
			{
				task = task.GetElementType();
			}
			if (!(task == null) && !(task == typeof(object)))
			{
				if (!(task == typeof(int)))
				{
					if (task == typeof(uint))
					{
						return bits.asUInt32;
					}
					if (task == typeof(short))
					{
						return bits.asInt16;
					}
					if (!(task == typeof(ushort)))
					{
						if (!(task == typeof(byte)))
						{
							if (task == typeof(sbyte))
							{
								return bits.asSByte;
							}
							if (task == typeof(bool))
							{
								return !IsZero();
							}
							if (task == typeof(long))
							{
								return bits.asInt64;
							}
							if (task == typeof(ulong))
							{
								return bits.asUInt64;
							}
							if (task == typeof(char))
							{
								return (char)bits.asInt64;
							}
							if (!task.IsEnum)
							{
								throw new InvalidStackOperandException();
							}
							return ToEnum(task);
						}
						return bits.asByte;
					}
					return bits.asUInt16;
				}
				return bits.asInt32;
			}
			return primitiveType switch
			{
				(PrimitiveType)1 => bits.asSByte,
				(PrimitiveType)2 => bits.asByte,
				(PrimitiveType)3 => bits.asInt16,
				(PrimitiveType)4 => bits.asUInt16,
				(PrimitiveType)5 => bits.asInt32,
				(PrimitiveType)6 => bits.asUInt32,
				(PrimitiveType)7 => bits.asInt64,
				(PrimitiveType)8 => bits.asUInt64,
				(PrimitiveType)11 => IsNonZero(),
				(PrimitiveType)15 => (char)bits.asInt32,
				_ => bits.asInt64,
			};
		}

		internal object ToEnum(Type asset)
		{
			Type underlyingType = Enum.GetUnderlyingType(asset);
			if (underlyingType == typeof(int))
			{
				return Enum.ToObject(asset, bits.asInt32);
			}
			if (!(underlyingType == typeof(uint)))
			{
				if (!(underlyingType == typeof(short)))
				{
					if (!(underlyingType == typeof(ushort)))
					{
						if (underlyingType == typeof(byte))
						{
							return Enum.ToObject(asset, bits.asByte);
						}
						if (underlyingType == typeof(sbyte))
						{
							return Enum.ToObject(asset, bits.asSByte);
						}
						if (underlyingType == typeof(long))
						{
							return Enum.ToObject(asset, bits.asInt64);
						}
						if (underlyingType == typeof(ulong))
						{
							return Enum.ToObject(asset, bits.asUInt64);
						}
						if (!(underlyingType == typeof(char)))
						{
							return Enum.ToObject(asset, bits.asInt64);
						}
						return Enum.ToObject(asset, (ushort)bits.asInt32);
					}
					return Enum.ToObject(asset, bits.asUInt16);
				}
				return Enum.ToObject(asset, bits.asInt16);
			}
			return Enum.ToObject(asset, bits.asUInt32);
		}

		public override Int32Value ToBoolean()
		{
			return new Int32Value(IsZero() ? 0 : 1);
		}

		internal override bool IsTrue()
		{
			return IsNonZero();
		}

		public Int32Value ToChar()
		{
			return new Int32Value(bits.asSByte, (PrimitiveType)15);
		}

		public override Int32Value ToSByte()
		{
			return new Int32Value(bits.asSByte, (PrimitiveType)1);
		}

		public override Int32Value ToByte()
		{
			return new Int32Value((uint)bits.asByte, (PrimitiveType)2);
		}

		public override Int32Value ToInt16()
		{
			return new Int32Value(bits.asInt16, (PrimitiveType)3);
		}

		public override Int32Value ToUInt16()
		{
			return new Int32Value((uint)bits.asUInt16, (PrimitiveType)4);
		}

		public override Int32Value ToInt32()
		{
			return new Int32Value(bits.asInt32, (PrimitiveType)5);
		}

		public override Int32Value ToUInt32()
		{
			return new Int32Value(bits.asUInt32, (PrimitiveType)6);
		}

		public override Int64Value ToInt64()
		{
			return new Int64Value(bits.asInt64, (PrimitiveType)7);
		}

		public override Int64Value ToUInt64()
		{
			return new Int64Value(bits.asUInt64, (PrimitiveType)8);
		}

		public override Int32Value ConvI1()
		{
			return ToSByte();
		}

		public override Int32Value ConvI2()
		{
			return ToInt16();
		}

		public override Int32Value ConvI4()
		{
			return ToInt32();
		}

		public override Int64Value ConvI8()
		{
			return ToInt64();
		}

		public override Int32Value ConvU1()
		{
			return ToByte();
		}

		public override Int32Value ConvU2()
		{
			return ToUInt16();
		}

		public override Int32Value ConvU4()
		{
			return ToUInt32();
		}

		public override Int64Value ConvU8()
		{
			return ToUInt64();
		}

		public override Int32Value ConvOvfI1()
		{
			return new Int32Value(checked((sbyte)bits.asInt64), (PrimitiveType)1);
		}

		public override Int32Value ConvOvfI1Un()
		{
			return new Int32Value(checked((sbyte)bits.asUInt64), (PrimitiveType)1);
		}

		public override Int32Value ConvOvfI2()
		{
			return new Int32Value(checked((short)bits.asInt64), (PrimitiveType)3);
		}

		public override Int32Value ConvOvfI2Un()
		{
			return new Int32Value(checked((short)bits.asUInt64), (PrimitiveType)3);
		}

		public override Int32Value ConvOvfI4()
		{
			return new Int32Value(checked((int)bits.asInt64), (PrimitiveType)5);
		}

		public override Int32Value ConvOvfI4Un()
		{
			return new Int32Value(checked((int)bits.asUInt64), (PrimitiveType)5);
		}

		public override Int64Value ConvOvfI8()
		{
			return new Int64Value(bits.asInt64, (PrimitiveType)7);
		}

		public override Int64Value ConvOvfI8Un()
		{
			return new Int64Value(checked((long)bits.asUInt64), (PrimitiveType)7);
		}

		public override Int32Value ConvOvfU1()
		{
			return new Int32Value(checked((byte)bits.asInt64), (PrimitiveType)2);
		}

		public override Int32Value ConvOvfU1Un()
		{
			return new Int32Value(checked((byte)bits.asUInt64), (PrimitiveType)2);
		}

		public override Int32Value ConvOvfU2()
		{
			return new Int32Value(checked((ushort)bits.asInt64), (PrimitiveType)4);
		}

		public override Int32Value ConvOvfU2Un()
		{
			return new Int32Value(checked((ushort)bits.asUInt64), (PrimitiveType)4);
		}

		public override Int32Value ConvOvfU4()
		{
			return new Int32Value(checked((uint)bits.asInt64), (PrimitiveType)6);
		}

		public override Int32Value ConvOvfU4Un()
		{
			return new Int32Value(checked((uint)bits.asUInt64), (PrimitiveType)6);
		}

		public override Int64Value ConvOvfU8()
		{
			return new Int64Value(checked((ulong)bits.asInt64), (PrimitiveType)8);
		}

		public override Int64Value ConvOvfU8Un()
		{
			return new Int64Value(bits.asUInt64, (PrimitiveType)8);
		}

		public override FloatingPointValue ConvR4()
		{
			return new FloatingPointValue(bits.asInt64);
		}

		public override FloatingPointValue ConvR8()
		{
			return new FloatingPointValue((double)bits.asInt64);
		}

		public override FloatingPointValue ConvRUn()
		{
			return new FloatingPointValue((double)bits.asUInt64);
		}

		public override NativeIntValue ConvI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvI8().bits.asInt64);
			}
			return new NativeIntValue(ConvI4().bits.asInt32);
		}

		public override NativeIntValue ConvU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4().bits.asInt32);
		}

		public override NativeIntValue ConvOvfU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfIUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8Un().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4Un().bits.asInt32);
		}

		public override NativeIntValue ConvOvfUUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(bits.asUInt64);
			}
			return new NativeIntValue((ulong)checked((uint)bits.asUInt64));
		}

		public override StackValue Neg()
		{
			return new Int64Value(-bits.asInt64);
		}

		public override StackValue Add(StackValue setup)
		{
			if (setup.IsManagedReference())
			{
				setup = setup.Dereference();
			}
			if (!setup.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 + ((Int64Value)setup).bits.asInt64);
		}

		public override StackValue AddOvf(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(checked(bits.asInt64 + ((Int64Value)def).bits.asInt64));
		}

		public override StackValue AddOvfUn(StackValue config)
		{
			if (config.IsManagedReference())
			{
				config = config.Dereference();
			}
			if (!config.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(checked(bits.asUInt64 + ((Int64Value)config).bits.asUInt64));
		}

		public override StackValue Sub(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (!v.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 - ((Int64Value)v).bits.asInt64);
		}

		public override StackValue SubOvf(StackValue ident)
		{
			if (ident.IsManagedReference())
			{
				ident = ident.Dereference();
			}
			if (!ident.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(checked(bits.asInt64 - ((Int64Value)ident).bits.asInt64));
		}

		public override StackValue SubOvfUn(StackValue value)
		{
			if (value.IsManagedReference())
			{
				value = value.Dereference();
			}
			if (!value.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(checked(bits.asUInt64 - ((Int64Value)value).bits.asUInt64));
		}

		public override StackValue Mul(StackValue config)
		{
			if (config.IsManagedReference())
			{
				config = config.Dereference();
			}
			if (!config.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 * ((Int64Value)config).bits.asInt64);
		}

		public override StackValue MulOvf(StackValue item)
		{
			if (item.IsManagedReference())
			{
				item = item.Dereference();
			}
			if (!item.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(checked(bits.asInt64 * ((Int64Value)item).bits.asInt64));
		}

		public override StackValue MulOvfUn(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			if (!init.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(checked(bits.asUInt64 * ((Int64Value)init).bits.asUInt64));
		}

		public override StackValue Div(StackValue res)
		{
			if (res.IsManagedReference())
			{
				res = res.Dereference();
			}
			if (!res.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 / ((Int64Value)res).bits.asInt64);
		}

		public override StackValue DivUn(StackValue key)
		{
			if (key.IsManagedReference())
			{
				key = key.Dereference();
			}
			if (!key.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asUInt64 / ((Int64Value)key).bits.asUInt64);
		}

		public override StackValue Rem(StackValue last)
		{
			if (last.IsManagedReference())
			{
				last = last.Dereference();
			}
			if (!last.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 % ((Int64Value)last).bits.asInt64);
		}

		public override StackValue RemUn(StackValue info)
		{
			if (info.IsManagedReference())
			{
				info = info.Dereference();
			}
			if (!info.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asUInt64 % ((Int64Value)info).bits.asUInt64);
		}

		public override StackValue And(StackValue item)
		{
			if (item.IsManagedReference())
			{
				item = item.Dereference();
			}
			if (!item.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 & ((Int64Value)item).bits.asInt64);
		}

		public override StackValue Or(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			if (!instance.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 | ((Int64Value)instance).bits.asInt64);
		}

		public override StackValue Not()
		{
			return new Int64Value(~bits.asInt64);
		}

		public override StackValue Xor(StackValue last)
		{
			if (last.IsManagedReference())
			{
				last = last.Dereference();
			}
			if (!last.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 ^ ((Int64Value)last).bits.asInt64);
		}

		public override StackValue Shl(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (v.IsInt64())
			{
				return new Int64Value(bits.asInt64 << ((Int64Value)v).bits.asInt32);
			}
			if (!v.IsNumericValue())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 << ((NumericValue)v).ToInt32().bits.asInt32);
		}

		public override StackValue Shr(StackValue var1)
		{
			if (var1.IsManagedReference())
			{
				var1 = var1.Dereference();
			}
			if (var1.IsInt64())
			{
				return new Int64Value(bits.asInt64 >> ((Int64Value)var1).bits.asInt32);
			}
			if (!var1.IsNumericValue())
			{
				throw new InvalidStackOperandException();
			}
			return new Int64Value(bits.asInt64 >> ((NumericValue)var1).ToInt32().bits.asInt32);
		}

		public override StackValue ShrUn(StackValue asset)
		{
			if (asset.IsManagedReference())
			{
				asset = asset.Dereference();
			}
			if (!asset.IsInt64())
			{
				if (!asset.IsNumericValue())
				{
					throw new InvalidStackOperandException();
				}
				return new Int64Value(bits.asUInt64 >> ((NumericValue)asset).ToInt32().bits.asInt32);
			}
			return new Int64Value(bits.asUInt64 >> ((Int64Value)asset).bits.asInt32);
		}

		public override string ToString()
		{
			if (primitiveType == (PrimitiveType)7)
			{
				return bits.asInt64.ToString();
			}
			return bits.asUInt64.ToString();
		}

		internal override StackValue Dereference()
		{
			return this;
		}

		internal override bool HoldsNumericValue()
		{
			return true;
		}

		internal override bool EqualTo(StackValue setup)
		{
			if (setup.IsObject())
			{
				return ((ObjectValue)setup).EqualTo(this);
			}
			if (setup.IsManagedReference())
			{
				return ((ManagedReference)setup).EqualTo(this);
			}
			StackValue stackValue = setup.Dereference();
			if (!stackValue.IsInt64())
			{
				return false;
			}
			return bits.asInt64 == ((Int64Value)stackValue).bits.asInt64;
		}

		private static NumericValue AsNumericValue(StackValue spec)
		{
			NumericValue numericValue = spec as NumericValue;
			if (numericValue == null && spec.IsManagedReference())
			{
				numericValue = spec.Dereference() as NumericValue;
			}
			return numericValue;
		}

		internal override bool NotEqualTo(StackValue first)
		{
			if (first.IsObject())
			{
				return false;
			}
			if (!first.IsManagedReference())
			{
				StackValue stackValue = first.Dereference();
				if (stackValue.IsInt64())
				{
					return bits.asUInt64 != ((Int64Value)stackValue).bits.asUInt64;
				}
				return false;
			}
			return ((ManagedReference)first).NotEqualTo(this);
		}

		public override bool GreaterOrEqual(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (!v.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asInt64 >= ((Int64Value)v).bits.asInt64;
		}

		public override bool GreaterOrEqualUn(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (!reference.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asUInt64 >= ((Int64Value)reference).bits.asUInt64;
		}

		public override bool GreaterThan(StackValue first)
		{
			if (first.IsManagedReference())
			{
				first = first.Dereference();
			}
			if (!first.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asInt64 > ((Int64Value)first).bits.asInt64;
		}

		public override bool GreaterThanUn(StackValue value)
		{
			if (value.IsManagedReference())
			{
				value = value.Dereference();
			}
			if (!value.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asUInt64 > ((Int64Value)value).bits.asUInt64;
		}

		public override bool LessOrEqual(StackValue setup)
		{
			if (setup.IsManagedReference())
			{
				setup = setup.Dereference();
			}
			if (!setup.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asInt64 <= ((Int64Value)setup).bits.asInt64;
		}

		public override bool LessOrEqualUn(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			if (!instance.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asUInt64 <= ((Int64Value)instance).bits.asUInt64;
		}

		public override bool LessThan(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asInt64 < ((Int64Value)def).bits.asInt64;
		}

		public override bool LessThanUn(StackValue res)
		{
			if (res.IsManagedReference())
			{
				res = res.Dereference();
			}
			if (!res.IsInt64())
			{
				throw new InvalidStackOperandException();
			}
			return bits.asUInt64 < ((Int64Value)res).bits.asUInt64;
		}
	}

	private class NativeIntValue : NumericValue
	{
		public NumericValue underlyingValue;

		public PrimitiveType primitiveType;

		internal void AssignOrStoreIndirect(StackValue ident)
		{
			if (ident.IsNativeInt())
			{
				underlyingValue = ((NativeIntValue)ident).underlyingValue;
				primitiveType = ((NativeIntValue)ident).primitiveType;
			}
			else
			{
				Assign(ident);
			}
		}

		internal unsafe override void Assign(StackValue key)
		{
			if (key.IsNativeInt())
			{
				if (IntPtr.Size == 8)
				{
					IntPtr intPtr = new IntPtr(((Int64Value)underlyingValue).bits.asInt64);
					IntPtr intPtr2 = new IntPtr(((Int64Value)((NativeIntValue)key).underlyingValue).bits.asInt64);
					*(long*)(void*)intPtr = intPtr2.ToInt64();
				}
				else
				{
					IntPtr intPtr3 = new IntPtr(((Int32Value)underlyingValue).bits.asInt32);
					IntPtr intPtr4 = new IntPtr(((Int32Value)((NativeIntValue)key).underlyingValue).bits.asInt32);
					*(int*)(void*)intPtr3 = intPtr4.ToInt32();
				}
				return;
			}
			object obj = key.ToObject(null);
			if (obj == null)
			{
				return;
			}
			IntPtr intPtr5 = ((IntPtr.Size != 8) ? new IntPtr(((Int32Value)underlyingValue).bits.asInt32) : new IntPtr(((Int64Value)underlyingValue).bits.asInt64));
			Type type = obj.GetType();
			if (type == typeof(string))
			{
				return;
			}
			if (type == typeof(byte))
			{
				*(byte*)(void*)intPtr5 = (byte)obj;
			}
			else if (!(type == typeof(sbyte)))
			{
				if (type == typeof(short))
				{
					*(short*)(void*)intPtr5 = (short)obj;
				}
				else if (type == typeof(ushort))
				{
					*(ushort*)(void*)intPtr5 = (ushort)obj;
				}
				else if (type == typeof(int))
				{
					*(int*)(void*)intPtr5 = (int)obj;
				}
				else if (type == typeof(uint))
				{
					*(uint*)(void*)intPtr5 = (uint)obj;
				}
				else if (!(type == typeof(long)))
				{
					if (!(type == typeof(ulong)))
					{
						if (!(type == typeof(float)))
						{
							if (type == typeof(double))
							{
								*(double*)(void*)intPtr5 = (double)obj;
							}
							else if (type == typeof(bool))
							{
								*(bool*)(void*)intPtr5 = (bool)obj;
							}
							else if (!(type == typeof(IntPtr)))
							{
								if (type == typeof(UIntPtr))
								{
									*(UIntPtr*)(void*)intPtr5 = (UIntPtr)obj;
									return;
								}
								if (!(type == typeof(char)))
								{
									throw new InvalidStackOperandException();
								}
								*(char*)(void*)intPtr5 = (char)obj;
							}
							else
							{
								*(IntPtr*)(void*)intPtr5 = (IntPtr)obj;
							}
						}
						else
						{
							*(float*)(void*)intPtr5 = (float)obj;
						}
					}
					else
					{
						*(ulong*)(void*)intPtr5 = (ulong)obj;
					}
				}
				else
				{
					*(long*)(void*)intPtr5 = (long)obj;
				}
			}
			else
			{
				*(sbyte*)(void*)intPtr5 = (sbyte)obj;
			}
		}

		internal override void StoreIndirect(StackValue res)
		{
			Assign(res);
		}

		public NativeIntValue(IntPtr init)
		{
			kind = (StackValueKind)3;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(init.ToInt64());
				primitiveType = (PrimitiveType)12;
			}
			else
			{
				underlyingValue = new Int32Value(init.ToInt32());
				primitiveType = (PrimitiveType)12;
			}
		}

		public NativeIntValue(UIntPtr v)
		{
			kind = (StackValueKind)3;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(v.ToUInt64());
				primitiveType = (PrimitiveType)12;
			}
			else
			{
				underlyingValue = new Int32Value(v.ToUInt32());
				primitiveType = (PrimitiveType)12;
			}
		}

		public NativeIntValue()
		{
			kind = (StackValueKind)3;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(0L);
				primitiveType = (PrimitiveType)12;
			}
			else
			{
				underlyingValue = new Int32Value(0);
				primitiveType = (PrimitiveType)12;
			}
		}

		public override NumericValue Clone()
		{
			return new NativeIntValue
			{
				underlyingValue = underlyingValue.Clone(),
				primitiveType = primitiveType
			};
		}

		public NativeIntValue(long last)
		{
			kind = (StackValueKind)3;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(last);
				primitiveType = (PrimitiveType)12;
			}
			else
			{
				underlyingValue = new Int32Value((int)last);
				primitiveType = (PrimitiveType)12;
			}
		}

		public NativeIntValue(long sumasset, PrimitiveType counter)
		{
			kind = (StackValueKind)3;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(sumasset);
				primitiveType = counter;
			}
			else
			{
				underlyingValue = new Int32Value((int)sumasset);
				primitiveType = counter;
			}
		}

		public NativeIntValue(ulong valuePtr)
		{
			kind = (StackValueKind)4;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(valuePtr);
				primitiveType = (PrimitiveType)13;
			}
			else
			{
				underlyingValue = new Int32Value((uint)valuePtr);
				primitiveType = (PrimitiveType)13;
			}
		}

		public NativeIntValue(ulong itemcounter, PrimitiveType cont)
		{
			kind = (StackValueKind)4;
			if (IntPtr.Size == 8)
			{
				underlyingValue = new Int64Value(itemcounter);
				primitiveType = cont;
			}
			else
			{
				underlyingValue = new Int32Value((uint)itemcounter);
				primitiveType = cont;
			}
		}

		public override bool IsZero()
		{
			return underlyingValue.IsZero();
		}

		public override bool IsNonZero()
		{
			return !IsZero();
		}

		internal override bool IsTrue()
		{
			return IsNonZero();
		}

		internal override bool IsPointer()
		{
			return true;
		}

		public override StackValue ConvertTo(PrimitiveType v)
		{
			return v switch
			{
				(PrimitiveType)1 => ToSByte(),
				(PrimitiveType)2 => ToByte(),
				(PrimitiveType)3 => ToInt16(),
				(PrimitiveType)4 => ToUInt16(),
				(PrimitiveType)5 => ToInt32(),
				(PrimitiveType)6 => ToUInt32(),
				(PrimitiveType)7 => ToInt64(),
				(PrimitiveType)8 => ToUInt64(),
				(PrimitiveType)11 => ToBoolean(),
				(PrimitiveType)12 => this,
				(PrimitiveType)13 => this,
				(PrimitiveType)16 => Clone(),
				_ => throw new Exception(((VMMessage)4/*cast due to .constrained prefix*/).ToString()),
			};
		}

		internal IntPtr ToIntPtr()
		{
			if (IntPtr.Size == 8)
			{
				return new IntPtr(((Int64Value)underlyingValue).bits.asInt64);
			}
			return new IntPtr(((Int32Value)underlyingValue).bits.asInt32);
		}

		internal override object ToObject(Type instance)
		{
			if (instance != null && instance.IsByRef)
			{
				instance = instance.GetElementType();
			}
			if (instance == typeof(IntPtr))
			{
				if (IntPtr.Size == 8)
				{
					return new IntPtr(((Int64Value)underlyingValue).bits.asInt64);
				}
				return new IntPtr(((Int32Value)underlyingValue).bits.asInt32);
			}
			if (!(instance == typeof(UIntPtr)))
			{
				if (!(instance == null) && !(instance == typeof(object)))
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					if (primitiveType == (PrimitiveType)12)
					{
						return new IntPtr(((Int64Value)underlyingValue).bits.asInt64);
					}
					return new UIntPtr(((Int64Value)underlyingValue).bits.asUInt64);
				}
				if (primitiveType == (PrimitiveType)12)
				{
					return new IntPtr(((Int64Value)underlyingValue).bits.asInt32);
				}
				return new UIntPtr(((Int32Value)underlyingValue).bits.asUInt32);
			}
			if (IntPtr.Size == 8)
			{
				return new UIntPtr(((Int64Value)underlyingValue).bits.asUInt64);
			}
			return new UIntPtr(((Int32Value)underlyingValue).bits.asUInt32);
		}

		public override Int32Value ToBoolean()
		{
			return underlyingValue.ToBoolean();
		}

		public override Int32Value ToSByte()
		{
			return underlyingValue.ToSByte();
		}

		public override Int32Value ToByte()
		{
			return underlyingValue.ToByte();
		}

		public override Int32Value ToInt16()
		{
			return underlyingValue.ToInt16();
		}

		public override Int32Value ToUInt16()
		{
			return underlyingValue.ToUInt16();
		}

		public override Int32Value ToInt32()
		{
			return underlyingValue.ToInt32();
		}

		public override Int32Value ToUInt32()
		{
			return underlyingValue.ToUInt32();
		}

		public override Int64Value ToInt64()
		{
			return underlyingValue.ToInt64();
		}

		public override Int64Value ToUInt64()
		{
			return underlyingValue.ToUInt64();
		}

		public override Int32Value ConvI1()
		{
			return ToSByte();
		}

		public override Int32Value ConvI2()
		{
			return ToInt16();
		}

		public override Int32Value ConvI4()
		{
			return ToInt32();
		}

		public override Int64Value ConvI8()
		{
			return ToInt64();
		}

		public override Int32Value ConvU1()
		{
			return ToByte();
		}

		public override Int32Value ConvU2()
		{
			return ToUInt16();
		}

		public override Int32Value ConvU4()
		{
			return ToUInt32();
		}

		public override Int64Value ConvU8()
		{
			return ToUInt64();
		}

		public override Int32Value ConvOvfI1()
		{
			return underlyingValue.ConvOvfI1();
		}

		public override Int32Value ConvOvfI1Un()
		{
			return underlyingValue.ConvOvfI1Un();
		}

		public override Int32Value ConvOvfI2()
		{
			return underlyingValue.ConvOvfI2();
		}

		public override Int32Value ConvOvfI2Un()
		{
			return underlyingValue.ConvOvfI2Un();
		}

		public override Int32Value ConvOvfI4()
		{
			return underlyingValue.ConvOvfI4();
		}

		public override Int32Value ConvOvfI4Un()
		{
			return underlyingValue.ConvOvfI4Un();
		}

		public override Int64Value ConvOvfI8()
		{
			return underlyingValue.ConvOvfI8();
		}

		public override Int64Value ConvOvfI8Un()
		{
			return underlyingValue.ConvOvfI8Un();
		}

		public override Int32Value ConvOvfU1()
		{
			return underlyingValue.ConvOvfU1();
		}

		public override Int32Value ConvOvfU1Un()
		{
			return underlyingValue.ConvOvfU1Un();
		}

		public override Int32Value ConvOvfU2()
		{
			return underlyingValue.ConvOvfU2();
		}

		public override Int32Value ConvOvfU2Un()
		{
			return underlyingValue.ConvOvfU2Un();
		}

		public override Int32Value ConvOvfU4()
		{
			return underlyingValue.ConvOvfU4();
		}

		public override Int32Value ConvOvfU4Un()
		{
			return underlyingValue.ConvOvfU4Un();
		}

		public override Int64Value ConvOvfU8()
		{
			return underlyingValue.ConvOvfU8();
		}

		public override Int64Value ConvOvfU8Un()
		{
			return underlyingValue.ConvOvfU8Un();
		}

		public override FloatingPointValue ConvR4()
		{
			return underlyingValue.ConvR4();
		}

		public override FloatingPointValue ConvR8()
		{
			return underlyingValue.ConvR8();
		}

		public override FloatingPointValue ConvRUn()
		{
			return underlyingValue.ConvRUn();
		}

		public override NativeIntValue ConvI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvI8().bits.asInt64);
			}
			return new NativeIntValue(ConvI4().bits.asInt32);
		}

		public override NativeIntValue ConvU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4().bits.asInt32);
		}

		public override NativeIntValue ConvOvfU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfIUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8Un().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4Un().bits.asInt32);
		}

		public override NativeIntValue ConvOvfUUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8Un().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4Un().bits.asUInt32);
		}

		public override StackValue Neg()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(-((Int64Value)underlyingValue).bits.asInt64);
			}
			return new NativeIntValue(-((Int32Value)underlyingValue).bits.asInt32);
		}

		public override StackValue Add(StackValue config)
		{
			if (config.IsManagedReference())
			{
				config = config.Dereference();
			}
			if (config.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 + ((Int32Value)config).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 + ((Int32Value)config).bits.asInt32);
			}
			if (!config.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 + ((NativeIntValue)config).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 + ((NativeIntValue)config).ToInt32().bits.asInt32);
		}

		public override StackValue AddOvf(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			checked
			{
				if (instance.IsInt32())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asInt64 + ((Int32Value)instance).ToInt64().bits.asInt64);
					}
					return new NativeIntValue(ToInt32().bits.asInt32 + ((Int32Value)instance).bits.asInt32);
				}
				if (instance.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asInt64 + ((NativeIntValue)instance).ToInt64().bits.asInt64);
					}
					return new NativeIntValue(ToInt32().bits.asInt32 + ((NativeIntValue)instance).ToInt32().bits.asInt32);
				}
				throw new InvalidStackOperandException();
			}
		}

		public override StackValue AddOvfUn(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			checked
			{
				if (reference.IsInt32())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asUInt64 + ((Int32Value)reference).bits.asUInt32);
					}
					return new NativeIntValue(ToInt32().bits.asUInt32 + ((Int32Value)reference).bits.asUInt32);
				}
				if (!reference.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asUInt64 + ((NativeIntValue)reference).ToInt64().bits.asUInt64);
				}
			}
			return new NativeIntValue((ulong)checked(ToInt32().bits.asUInt32 + ((NativeIntValue)reference).ToInt32().bits.asUInt32));
		}

		public override StackValue Sub(StackValue i)
		{
			if (i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (!i.IsInt32())
			{
				if (i.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asInt64 - ((NativeIntValue)i).ToInt64().bits.asInt64);
					}
					return new NativeIntValue(ToInt32().bits.asInt32 - ((NativeIntValue)i).ToInt32().bits.asInt32);
				}
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 - ((Int32Value)i).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 - ((Int32Value)i).bits.asInt32);
		}

		public StackValue SubReversed(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (reference.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((Int32Value)reference).ToInt64().bits.asInt64 - ToInt64().bits.asInt64);
				}
				return new NativeIntValue(((Int32Value)reference).bits.asInt32 - ToInt32().bits.asInt32);
			}
			if (reference.IsNativeInt())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((NativeIntValue)reference).ToInt64().bits.asInt64 - ToInt64().bits.asInt64);
				}
				return new NativeIntValue(((NativeIntValue)reference).ToInt32().bits.asInt32 - ToInt32().bits.asInt32);
			}
			throw new InvalidStackOperandException();
		}

		public override StackValue SubOvf(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			checked
			{
				if (!init.IsInt32())
				{
					if (init.IsNativeInt())
					{
						if (IntPtr.Size == 8)
						{
							return new NativeIntValue(ToInt64().bits.asInt64 - ((NativeIntValue)init).ToInt64().bits.asInt64);
						}
						return new NativeIntValue(ToInt32().bits.asInt32 - ((NativeIntValue)init).ToInt32().bits.asInt32);
					}
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 - ((Int32Value)init).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 - ((Int32Value)init).bits.asInt32);
			}
		}

		public StackValue SubOvfReversed(StackValue config)
		{
			if (config.IsManagedReference())
			{
				config = config.Dereference();
			}
			checked
			{
				if (!config.IsInt32())
				{
					if (!config.IsNativeInt())
					{
						throw new InvalidStackOperandException();
					}
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(((NativeIntValue)config).ToInt64().bits.asInt64 - ToInt64().bits.asInt64);
					}
					return new NativeIntValue(((NativeIntValue)config).ToInt32().bits.asInt32 - ToInt32().bits.asInt32);
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((Int32Value)config).ToInt64().bits.asInt64 - ToInt64().bits.asInt64);
				}
				return new NativeIntValue(((Int32Value)config).bits.asInt32 - ToInt32().bits.asInt32);
			}
		}

		public override StackValue SubOvfUn(StackValue key)
		{
			if (key.IsManagedReference())
			{
				key = key.Dereference();
			}
			checked
			{
				if (key.IsInt32())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asUInt64 - ((Int32Value)key).bits.asUInt32);
					}
					return new NativeIntValue(ToInt32().bits.asUInt32 - ((Int32Value)key).bits.asUInt32);
				}
				if (!key.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asUInt64 - ((NativeIntValue)key).ToInt64().bits.asUInt64);
				}
			}
			return new NativeIntValue((ulong)checked(ToInt32().bits.asUInt32 - ((NativeIntValue)key).ToInt32().bits.asUInt32));
		}

		public StackValue SubOvfUnReversed(StackValue config)
		{
			if (config.IsManagedReference())
			{
				config = config.Dereference();
			}
			if (!config.IsInt32())
			{
				if (config.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(checked(((NativeIntValue)config).ToInt64().bits.asUInt64 - ToInt64().bits.asUInt64));
					}
					return new NativeIntValue((ulong)checked(((NativeIntValue)config).ToInt32().bits.asUInt32 - ToInt32().bits.asUInt32));
				}
				throw new InvalidStackOperandException();
			}
			checked
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((Int32Value)config).bits.asUInt32 - ToInt64().bits.asUInt64);
				}
				return new NativeIntValue(((Int32Value)config).bits.asUInt32 - ToInt32().bits.asUInt32);
			}
		}

		public override StackValue Mul(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (def.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 * ((Int32Value)def).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 * ((Int32Value)def).bits.asInt32);
			}
			if (!def.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 * ((NativeIntValue)def).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 * ((NativeIntValue)def).ToInt32().bits.asInt32);
		}

		public override StackValue MulOvf(StackValue key)
		{
			if (key.IsManagedReference())
			{
				key = key.Dereference();
			}
			checked
			{
				if (!key.IsInt32())
				{
					if (!key.IsNativeInt())
					{
						throw new InvalidStackOperandException();
					}
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asInt64 * ((NativeIntValue)key).ToInt64().bits.asInt64);
					}
					return new NativeIntValue(ToInt32().bits.asInt32 * ((NativeIntValue)key).ToInt32().bits.asInt32);
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 * ((Int32Value)key).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 * ((Int32Value)key).bits.asInt32);
			}
		}

		public override StackValue MulOvfUn(StackValue var1)
		{
			if (var1.IsManagedReference())
			{
				var1 = var1.Dereference();
			}
			checked
			{
				if (var1.IsInt32())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asUInt64 * ((Int32Value)var1).bits.asUInt32);
					}
					return new NativeIntValue(ToInt32().bits.asUInt32 * ((Int32Value)var1).bits.asUInt32);
				}
			}
			if (var1.IsNativeInt())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(checked(ToInt64().bits.asUInt64 * ((NativeIntValue)var1).ToInt64().bits.asUInt64));
				}
				return new NativeIntValue((ulong)checked(ToInt32().bits.asUInt32 * ((NativeIntValue)var1).ToInt32().bits.asUInt32));
			}
			throw new InvalidStackOperandException();
		}

		public override StackValue Div(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			if (!init.IsInt32())
			{
				if (!init.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 / ((NativeIntValue)init).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 / ((NativeIntValue)init).ToInt32().bits.asInt32);
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 / ((Int32Value)init).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 / ((Int32Value)init).bits.asInt32);
		}

		public StackValue DivReversed(StackValue first)
		{
			if (first.IsManagedReference())
			{
				first = first.Dereference();
			}
			if (!first.IsInt32())
			{
				if (!first.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((NativeIntValue)first).ToInt64().bits.asInt64 / ToInt64().bits.asInt64);
				}
				return new NativeIntValue(((NativeIntValue)first).ToInt32().bits.asInt32 / ToInt32().bits.asInt32);
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(((Int32Value)first).ToInt64().bits.asInt64 / ToInt64().bits.asInt64);
			}
			return new NativeIntValue(((Int32Value)first).bits.asInt32 / ToInt32().bits.asInt32);
		}

		public override StackValue DivUn(StackValue task)
		{
			if (task.IsManagedReference())
			{
				task = task.Dereference();
			}
			if (!task.IsInt32())
			{
				if (!task.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asUInt64 / ((NativeIntValue)task).ToInt64().bits.asUInt64);
				}
				return new NativeIntValue((ulong)(ToInt32().bits.asUInt32 / ((NativeIntValue)task).ToInt32().bits.asUInt32));
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asUInt64 / ((Int32Value)task).ToInt64().bits.asUInt64);
			}
			return new NativeIntValue(ToInt32().bits.asUInt32 / ((Int32Value)task).bits.asUInt32);
		}

		public StackValue DivUnReversed(StackValue ident)
		{
			if (ident.IsManagedReference())
			{
				ident = ident.Dereference();
			}
			if (!ident.IsInt32())
			{
				if (!ident.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((NativeIntValue)ident).ToInt64().bits.asUInt64 / ToInt64().bits.asUInt64);
				}
				return new NativeIntValue((ulong)(((NativeIntValue)ident).ToInt32().bits.asUInt32 / ToInt32().bits.asUInt32));
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(((Int32Value)ident).ToInt64().bits.asUInt64 / ToInt64().bits.asUInt64);
			}
			return new NativeIntValue(((Int32Value)ident).bits.asUInt32 / ToInt32().bits.asUInt32);
		}

		public override StackValue Rem(StackValue setup)
		{
			if (setup.IsManagedReference())
			{
				setup = setup.Dereference();
			}
			if (setup.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 % ((Int32Value)setup).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 % ((Int32Value)setup).bits.asInt32);
			}
			if (!setup.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 % ((NativeIntValue)setup).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 % ((NativeIntValue)setup).ToInt32().bits.asInt32);
		}

		public StackValue RemReversed(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			if (!init.IsInt32())
			{
				if (init.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(((NativeIntValue)init).ToInt64().bits.asInt64 % ToInt64().bits.asInt64);
					}
					return new NativeIntValue(((NativeIntValue)init).ToInt32().bits.asInt32 % ToInt32().bits.asInt32);
				}
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(((Int32Value)init).ToInt64().bits.asInt64 % ToInt64().bits.asInt64);
			}
			return new NativeIntValue(((Int32Value)init).bits.asInt32 % ToInt32().bits.asInt32);
		}

		public override StackValue RemUn(StackValue i)
		{
			if (i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (i.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asUInt64 % ((Int32Value)i).ToInt64().bits.asUInt64);
				}
				return new NativeIntValue(ToInt32().bits.asUInt32 % ((Int32Value)i).bits.asUInt32);
			}
			if (!i.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asUInt64 % ((NativeIntValue)i).ToInt64().bits.asUInt64);
			}
			return new NativeIntValue((ulong)(ToInt32().bits.asUInt32 % ((NativeIntValue)i).ToInt32().bits.asUInt32));
		}

		public StackValue RemUnReversed(StackValue setup)
		{
			if (setup.IsManagedReference())
			{
				setup = setup.Dereference();
			}
			if (setup.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(((Int32Value)setup).ToInt64().bits.asUInt64 % ToInt64().bits.asUInt64);
				}
				return new NativeIntValue(((Int32Value)setup).bits.asUInt32 % ToInt32().bits.asUInt32);
			}
			if (!setup.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(((NativeIntValue)setup).ToInt64().bits.asUInt64 % ToInt64().bits.asUInt64);
			}
			return new NativeIntValue((ulong)(((NativeIntValue)setup).ToInt32().bits.asUInt32 % ToInt32().bits.asUInt32));
		}

		public override StackValue And(StackValue param)
		{
			if (param.IsManagedReference())
			{
				param = param.Dereference();
			}
			if (!param.IsInt32())
			{
				if (param.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asInt64 & ((NativeIntValue)param).ToInt64().bits.asInt64);
					}
					return new NativeIntValue(ToInt32().bits.asInt32 & ((NativeIntValue)param).ToInt32().bits.asInt32);
				}
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 & ((Int32Value)param).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 & ((Int32Value)param).bits.asInt32);
		}

		public override StackValue Or(StackValue info)
		{
			if (info.IsManagedReference())
			{
				info = info.Dereference();
			}
			if (info.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 | ((Int32Value)info).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 | ((Int32Value)info).bits.asInt32);
			}
			if (!info.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 | ((NativeIntValue)info).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 | ((NativeIntValue)info).ToInt32().bits.asInt32);
		}

		public override StackValue Not()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(~ToInt64().bits.asInt64);
			}
			return new NativeIntValue(~ToInt32().bits.asInt32);
		}

		public override StackValue Xor(StackValue info)
		{
			if (info.IsManagedReference())
			{
				info = info.Dereference();
			}
			if (info.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 ^ ((Int32Value)info).ToInt64().bits.asInt64);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 ^ ((Int32Value)info).bits.asInt32);
			}
			if (!info.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 ^ ((NativeIntValue)info).ToInt64().bits.asInt64);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 ^ ((NativeIntValue)info).ToInt32().bits.asInt32);
		}

		public override StackValue Shl(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (!v.IsInt32())
			{
				if (!v.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asInt64 << ((NativeIntValue)v).ToInt64().bits.asInt32);
				}
				return new NativeIntValue(ToInt32().bits.asInt32 << ((NativeIntValue)v).ToInt32().bits.asInt32);
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 << ((Int32Value)v).bits.asInt32);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 << ((Int32Value)v).bits.asInt32);
		}

		public override StackValue Shr(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsInt32())
			{
				if (def.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return new NativeIntValue(ToInt64().bits.asInt64 >> ((NativeIntValue)def).ToInt64().bits.asInt32);
					}
					return new NativeIntValue(ToInt32().bits.asInt32 >> ((NativeIntValue)def).ToInt32().bits.asInt32);
				}
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ToInt64().bits.asInt64 >> ((Int32Value)def).bits.asInt32);
			}
			return new NativeIntValue(ToInt32().bits.asInt32 >> ((Int32Value)def).bits.asInt32);
		}

		public override StackValue ShrUn(StackValue i)
		{
			if (i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (i.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asUInt64 >> ((Int32Value)i).bits.asInt32);
				}
				return new NativeIntValue(ToInt32().bits.asUInt32 >> ((Int32Value)i).bits.asInt32);
			}
			if (i.IsNativeInt())
			{
				if (IntPtr.Size == 8)
				{
					return new NativeIntValue(ToInt64().bits.asUInt64 >> ((NativeIntValue)i).ToInt64().bits.asInt32);
				}
				return new NativeIntValue(ToInt32().bits.asUInt32 >> ((NativeIntValue)i).ToInt32().bits.asInt32);
			}
			throw new InvalidStackOperandException();
		}

		public StackValue ShrUnReversed(Int32Value value)
		{
			return new NativeIntValue(value.bits.asUInt32 >> ToInt32().bits.asInt32);
		}

		public StackValue ShrReversed(Int32Value i)
		{
			return new NativeIntValue(i.bits.asInt32 >> ToInt64().bits.asInt32);
		}

		public StackValue ShlReversed(Int32Value instance)
		{
			return new NativeIntValue(instance.bits.asInt32 << ToInt64().bits.asInt32);
		}

		public override string ToString()
		{
			return underlyingValue.ToString();
		}

		internal override StackValue Dereference()
		{
			return this;
		}

		internal override bool HoldsNumericValue()
		{
			return true;
		}

		internal override bool EqualTo(StackValue last)
		{
			if (!last.IsObject())
			{
				if (last.IsManagedReference())
				{
					return ((ManagedReference)last).EqualTo(this);
				}
				StackValue stackValue = last.Dereference();
				if (!stackValue.HoldsNumericValue())
				{
					return false;
				}
				if (!stackValue.IsInt32())
				{
					if (stackValue.IsNativeInt())
					{
						_ = IntPtr.Size;
						return ToInt64().bits.asInt64 == ((NativeIntValue)last).ToInt64().bits.asInt64;
					}
					return false;
				}
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asInt64 == ((Int32Value)last).ToInt64().bits.asInt64;
				}
				return ToInt32().bits.asInt32 == ((Int32Value)last).bits.asInt32;
			}
			return false;
		}

		internal override bool NotEqualTo(StackValue param)
		{
			if (param.IsObject())
			{
				return false;
			}
			if (!param.IsManagedReference())
			{
				StackValue stackValue = param.Dereference();
				if (stackValue.HoldsNumericValue())
				{
					if (!stackValue.IsInt32())
					{
						if (stackValue.IsNativeInt())
						{
							_ = IntPtr.Size;
							return ToInt64().bits.asUInt64 != ((NativeIntValue)param).ToInt64().bits.asUInt64;
						}
						return false;
					}
					if (IntPtr.Size == 8)
					{
						return ToInt64().bits.asUInt64 != ((Int32Value)param).ToInt64().bits.asUInt64;
					}
					return ToInt32().bits.asUInt32 != ((Int32Value)param).bits.asUInt32;
				}
				return false;
			}
			return ((ManagedReference)param).NotEqualTo(this);
		}

		public override bool GreaterOrEqual(StackValue setup)
		{
			if (setup.IsManagedReference())
			{
				setup = setup.Dereference();
			}
			if (!setup.IsInt32())
			{
				if (setup.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return ToInt64().bits.asInt64 >= ((NativeIntValue)setup).ToInt64().bits.asInt64;
					}
					return ToInt32().bits.asInt32 >= ((NativeIntValue)setup).ToInt32().bits.asInt32;
				}
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return ToInt64().bits.asInt64 >= ((Int32Value)setup).ToInt64().bits.asInt64;
			}
			return ToInt32().bits.asInt32 >= ((Int32Value)setup).bits.asInt32;
		}

		public override bool GreaterOrEqualUn(StackValue info)
		{
			if (info.IsManagedReference())
			{
				info = info.Dereference();
			}
			if (!info.IsInt32())
			{
				if (!info.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asUInt64 >= ((NativeIntValue)info).ToInt64().bits.asUInt64;
				}
				return ToInt32().bits.asUInt32 >= ((NativeIntValue)info).ToInt32().bits.asUInt32;
			}
			if (IntPtr.Size == 8)
			{
				return ToInt64().bits.asUInt64 >= ((Int32Value)info).ToInt64().bits.asUInt64;
			}
			return ToInt32().bits.asUInt32 >= ((Int32Value)info).bits.asUInt32;
		}

		public override bool GreaterThan(StackValue first)
		{
			if (first.IsManagedReference())
			{
				first = first.Dereference();
			}
			if (!first.IsInt32())
			{
				if (first.IsNativeInt())
				{
					if (IntPtr.Size == 8)
					{
						return ToInt64().bits.asInt64 > ((NativeIntValue)first).ToInt64().bits.asInt64;
					}
					return ToInt32().bits.asInt32 > ((NativeIntValue)first).ToInt32().bits.asInt32;
				}
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return ToInt64().bits.asInt64 > ((Int32Value)first).ToInt64().bits.asInt64;
			}
			return ToInt32().bits.asInt32 > ((Int32Value)first).bits.asInt32;
		}

		public override bool GreaterThanUn(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (reference.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asUInt64 > ((Int32Value)reference).ToInt64().bits.asUInt64;
				}
				return ToInt32().bits.asUInt32 > ((Int32Value)reference).bits.asUInt32;
			}
			if (reference.IsNativeInt())
			{
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asUInt64 > ((NativeIntValue)reference).ToInt64().bits.asUInt64;
				}
				return ToInt32().bits.asUInt32 > ((NativeIntValue)reference).ToInt32().bits.asUInt32;
			}
			throw new InvalidStackOperandException();
		}

		public override bool LessOrEqual(StackValue init)
		{
			if (init.IsManagedReference())
			{
				init = init.Dereference();
			}
			if (!init.IsInt32())
			{
				if (!init.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asInt64 <= ((NativeIntValue)init).ToInt64().bits.asInt64;
				}
				return ToInt32().bits.asInt32 <= ((NativeIntValue)init).ToInt32().bits.asInt32;
			}
			if (IntPtr.Size == 8)
			{
				return ToInt64().bits.asInt64 <= ((Int32Value)init).ToInt64().bits.asInt64;
			}
			return ToInt32().bits.asInt32 <= ((Int32Value)init).bits.asInt32;
		}

		public override bool LessOrEqualUn(StackValue value)
		{
			if (value.IsManagedReference())
			{
				value = value.Dereference();
			}
			if (value.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asUInt64 <= ((Int32Value)value).ToInt64().bits.asUInt64;
				}
				return ToInt32().bits.asUInt32 <= ((Int32Value)value).bits.asUInt32;
			}
			if (!value.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return ToInt64().bits.asUInt64 <= ((NativeIntValue)value).ToInt64().bits.asUInt64;
			}
			return ToInt32().bits.asUInt32 <= ((NativeIntValue)value).ToInt32().bits.asUInt32;
		}

		public override bool LessThan(StackValue param)
		{
			if (param.IsManagedReference())
			{
				param = param.Dereference();
			}
			if (param.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asInt64 < ((Int32Value)param).ToInt64().bits.asInt64;
				}
				return ToInt32().bits.asInt32 < ((Int32Value)param).bits.asInt32;
			}
			if (!param.IsNativeInt())
			{
				throw new InvalidStackOperandException();
			}
			if (IntPtr.Size == 8)
			{
				return ToInt64().bits.asInt64 < ((NativeIntValue)param).ToInt64().bits.asInt64;
			}
			return ToInt32().bits.asInt32 < ((NativeIntValue)param).ToInt32().bits.asInt32;
		}

		public override bool LessThanUn(StackValue asset)
		{
			if (asset.IsManagedReference())
			{
				asset = asset.Dereference();
			}
			if (asset.IsInt32())
			{
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asUInt64 < ((Int32Value)asset).ToInt64().bits.asUInt64;
				}
				return ToInt32().bits.asUInt32 < ((Int32Value)asset).bits.asUInt32;
			}
			if (asset.IsNativeInt())
			{
				if (IntPtr.Size == 8)
				{
					return ToInt64().bits.asUInt64 < ((NativeIntValue)asset).ToInt64().bits.asUInt64;
				}
				return ToInt32().bits.asUInt32 < ((NativeIntValue)asset).ToInt32().bits.asUInt32;
			}
			throw new InvalidStackOperandException();
		}
	}

	private abstract class NumericValue : StackValue
	{
		public abstract bool IsZero();

		public abstract bool IsNonZero();

		public abstract StackValue ConvertTo(PrimitiveType reference);

		public abstract Int32Value ToBoolean();

		public abstract Int32Value ToSByte();

		public abstract Int32Value ToByte();

		public abstract Int32Value ToInt16();

		public abstract Int32Value ToUInt16();

		public abstract Int32Value ToInt32();

		public abstract Int32Value ToUInt32();

		public abstract Int64Value ToInt64();

		public abstract Int64Value ToUInt64();

		public abstract Int32Value ConvI1();

		public abstract Int32Value ConvI2();

		public abstract Int32Value ConvI4();

		public abstract Int64Value ConvI8();

		public abstract Int32Value ConvU1();

		public abstract Int32Value ConvU2();

		public abstract Int32Value ConvU4();

		public abstract Int64Value ConvU8();

		public abstract Int32Value ConvOvfI1();

		public abstract Int32Value ConvOvfI1Un();

		public abstract Int32Value ConvOvfI2();

		public abstract Int32Value ConvOvfI2Un();

		public abstract Int32Value ConvOvfI4();

		public abstract Int32Value ConvOvfI4Un();

		public abstract Int64Value ConvOvfI8();

		public abstract Int64Value ConvOvfI8Un();

		public abstract Int32Value ConvOvfU1();

		public abstract Int32Value ConvOvfU1Un();

		public abstract Int32Value ConvOvfU2();

		public abstract Int32Value ConvOvfU2Un();

		public abstract Int32Value ConvOvfU4();

		public abstract Int32Value ConvOvfU4Un();

		public abstract Int64Value ConvOvfU8();

		public abstract Int64Value ConvOvfU8Un();

		public abstract FloatingPointValue ConvR4();

		public abstract FloatingPointValue ConvR8();

		public abstract FloatingPointValue ConvRUn();

		public abstract NativeIntValue ConvI();

		public abstract NativeIntValue ConvU();

		public abstract NativeIntValue ConvOvfI();

		public abstract NativeIntValue ConvOvfU();

		public abstract NativeIntValue ConvOvfIUn();

		public abstract NativeIntValue ConvOvfUUn();

		public abstract StackValue Neg();

		public abstract StackValue Add(StackValue value);

		public abstract StackValue AddOvf(StackValue item);

		public abstract StackValue AddOvfUn(StackValue setup);

		public abstract StackValue Sub(StackValue i);

		public abstract StackValue SubOvf(StackValue config);

		public abstract StackValue SubOvfUn(StackValue v);

		public abstract StackValue Mul(StackValue def);

		public abstract StackValue MulOvf(StackValue info);

		public abstract StackValue MulOvfUn(StackValue var1);

		public abstract StackValue Div(StackValue setup);

		public abstract StackValue DivUn(StackValue def);

		public abstract StackValue Rem(StackValue config);

		public abstract StackValue RemUn(StackValue setup);

		public abstract StackValue And(StackValue task);

		public abstract StackValue Or(StackValue asset);

		public abstract StackValue Not();

		public abstract StackValue Xor(StackValue asset);

		public abstract NumericValue Clone();

		public abstract StackValue Shl(StackValue task);

		public abstract StackValue Shr(StackValue key);

		public abstract StackValue ShrUn(StackValue def);

		public abstract bool GreaterOrEqual(StackValue asset);

		public abstract bool GreaterOrEqualUn(StackValue last);

		public abstract bool GreaterThan(StackValue var1);

		public abstract bool GreaterThanUn(StackValue value);

		public abstract bool LessOrEqual(StackValue item);

		public abstract bool LessOrEqualUn(StackValue spec);

		public abstract bool LessThan(StackValue first);

		public abstract bool LessThanUn(StackValue param);

		internal override bool IsNumericValue()
		{
			return true;
		}
	}

	private class FloatingPointValue : NumericValue
	{
		public double value;

		public PrimitiveType primitiveType;

		internal override void Assign(StackValue asset)
		{
			value = ((FloatingPointValue)asset).value;
			primitiveType = ((FloatingPointValue)asset).primitiveType;
		}

		internal override void StoreIndirect(StackValue asset)
		{
			Assign(asset);
		}

		public FloatingPointValue(double asset)
		{
			kind = (StackValueKind)5;
			primitiveType = (PrimitiveType)10;
			value = asset;
		}

		public FloatingPointValue(FloatingPointValue asset)
		{
			kind = asset.kind;
			primitiveType = asset.primitiveType;
			value = asset.value;
		}

		public override NumericValue Clone()
		{
			return new FloatingPointValue(this);
		}

		public FloatingPointValue(double v, PrimitiveType col)
		{
			kind = (StackValueKind)5;
			value = v;
			primitiveType = col;
		}

		public FloatingPointValue(float config)
		{
			kind = (StackValueKind)5;
			value = config;
			primitiveType = (PrimitiveType)9;
		}

		public FloatingPointValue(float ident, PrimitiveType attr)
		{
			kind = (StackValueKind)5;
			value = ident;
			primitiveType = attr;
		}

		public override bool IsZero()
		{
			return value == 0.0;
		}

		public override bool IsNonZero()
		{
			return !IsZero();
		}

		public override string ToString()
		{
			return value.ToString();
		}

		public override StackValue ConvertTo(PrimitiveType i)
		{
			return i switch
			{
				(PrimitiveType)1 => ToSByte(),
				(PrimitiveType)2 => ToByte(),
				(PrimitiveType)3 => ToInt16(),
				(PrimitiveType)4 => ToUInt16(),
				(PrimitiveType)5 => ToInt32(),
				(PrimitiveType)6 => ToUInt32(),
				(PrimitiveType)7 => ToInt64(),
				(PrimitiveType)8 => ToUInt64(),
				(PrimitiveType)9 => ConvR4(),
				(PrimitiveType)10 => ConvR8(),
				(PrimitiveType)11 => ToBoolean(),
				_ => throw new Exception(((VMMessage)4/*cast due to .constrained prefix*/).ToString()),
			};
		}

		internal override object ToObject(Type reference)
		{
			if (reference != null && reference.IsByRef)
			{
				reference = reference.GetElementType();
			}
			if (!(reference == typeof(float)))
			{
				if (reference == typeof(double))
				{
					return value;
				}
				if ((reference == null || reference == typeof(object)) && primitiveType == (PrimitiveType)9)
				{
					return (float)value;
				}
				return value;
			}
			return (float)value;
		}

		public override Int32Value ToBoolean()
		{
			return new Int32Value(IsZero() ? 1 : 0);
		}

		internal override bool IsTrue()
		{
			return IsNonZero();
		}

		public override Int32Value ToSByte()
		{
			return new Int32Value((sbyte)value, (PrimitiveType)1);
		}

		public override Int32Value ToByte()
		{
			return new Int32Value((uint)(byte)value, (PrimitiveType)2);
		}

		public override Int32Value ToInt16()
		{
			return new Int32Value((short)value, (PrimitiveType)3);
		}

		public override Int32Value ToUInt16()
		{
			return new Int32Value((uint)(ushort)value, (PrimitiveType)4);
		}

		public override Int32Value ToInt32()
		{
			return new Int32Value((int)value, (PrimitiveType)5);
		}

		public override Int32Value ToUInt32()
		{
			return new Int32Value((uint)value, (PrimitiveType)6);
		}

		public override Int64Value ToInt64()
		{
			return new Int64Value((long)value, (PrimitiveType)7);
		}

		public override Int64Value ToUInt64()
		{
			return new Int64Value((ulong)value, (PrimitiveType)8);
		}

		public override Int32Value ConvI1()
		{
			return ToSByte();
		}

		public override Int32Value ConvI2()
		{
			return ToInt16();
		}

		public override Int32Value ConvI4()
		{
			return ToInt32();
		}

		public override Int64Value ConvI8()
		{
			return ToInt64();
		}

		public override Int32Value ConvU1()
		{
			return ToByte();
		}

		public override Int32Value ConvU2()
		{
			return ToUInt16();
		}

		public override Int32Value ConvU4()
		{
			return ToUInt32();
		}

		public override Int64Value ConvU8()
		{
			return ToUInt64();
		}

		public override Int32Value ConvOvfI1()
		{
			return new Int32Value(checked((sbyte)value), (PrimitiveType)1);
		}

		public override Int32Value ConvOvfI1Un()
		{
			return new Int32Value(checked((sbyte)value), (PrimitiveType)1);
		}

		public override Int32Value ConvOvfI2()
		{
			return new Int32Value(checked((short)value), (PrimitiveType)3);
		}

		public override Int32Value ConvOvfI2Un()
		{
			return new Int32Value(checked((short)value), (PrimitiveType)3);
		}

		public override Int32Value ConvOvfI4()
		{
			return new Int32Value(checked((int)value), (PrimitiveType)5);
		}

		public override Int32Value ConvOvfI4Un()
		{
			return new Int32Value(checked((int)value), (PrimitiveType)5);
		}

		public override Int64Value ConvOvfI8()
		{
			return new Int64Value(checked((long)value), (PrimitiveType)7);
		}

		public override Int64Value ConvOvfI8Un()
		{
			return new Int64Value(checked((long)value), (PrimitiveType)7);
		}

		public override Int32Value ConvOvfU1()
		{
			return new Int32Value(checked((byte)value), (PrimitiveType)2);
		}

		public override Int32Value ConvOvfU1Un()
		{
			return new Int32Value(checked((byte)value), (PrimitiveType)2);
		}

		public override Int32Value ConvOvfU2()
		{
			return new Int32Value(checked((ushort)value), (PrimitiveType)4);
		}

		public override Int32Value ConvOvfU2Un()
		{
			return new Int32Value(checked((ushort)value), (PrimitiveType)4);
		}

		public override Int32Value ConvOvfU4()
		{
			return new Int32Value(checked((uint)value), (PrimitiveType)6);
		}

		public override Int32Value ConvOvfU4Un()
		{
			return new Int32Value(checked((uint)value), (PrimitiveType)6);
		}

		public override Int64Value ConvOvfU8()
		{
			return new Int64Value(checked((ulong)value), (PrimitiveType)8);
		}

		public override Int64Value ConvOvfU8Un()
		{
			return new Int64Value(checked((ulong)value), (PrimitiveType)8);
		}

		public override FloatingPointValue ConvR4()
		{
			return new FloatingPointValue((float)value, (PrimitiveType)9);
		}

		public override FloatingPointValue ConvR8()
		{
			return new FloatingPointValue(value, (PrimitiveType)10);
		}

		public override FloatingPointValue ConvRUn()
		{
			return new FloatingPointValue(value);
		}

		public override NativeIntValue ConvI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvI8().bits.asInt64);
			}
			return new NativeIntValue(ConvI4().bits.asInt32);
		}

		public override NativeIntValue ConvU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfI()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4().bits.asInt32);
		}

		public override NativeIntValue ConvOvfU()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4().bits.asUInt32);
		}

		public override NativeIntValue ConvOvfIUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfI8Un().bits.asInt64);
			}
			return new NativeIntValue(ConvOvfI4Un().bits.asInt32);
		}

		public override NativeIntValue ConvOvfUUn()
		{
			if (IntPtr.Size == 8)
			{
				return new NativeIntValue(ConvOvfU8Un().bits.asUInt64);
			}
			return new NativeIntValue((ulong)ConvOvfU4Un().bits.asUInt32);
		}

		public override StackValue Neg()
		{
			if (primitiveType == (PrimitiveType)9)
			{
				return new FloatingPointValue((float)(0.0 - value));
			}
			return new FloatingPointValue(0.0 - value);
		}

		public override StackValue Add(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (!v.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value + ((FloatingPointValue)v).value);
		}

		public override StackValue AddOvf(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (!reference.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value + ((FloatingPointValue)reference).value);
		}

		public override StackValue AddOvfUn(StackValue ident)
		{
			if (ident.IsManagedReference())
			{
				ident = ident.Dereference();
			}
			if (!ident.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value + ((FloatingPointValue)ident).value);
		}

		public override StackValue Sub(StackValue spec)
		{
			if (spec.IsManagedReference())
			{
				spec = spec.Dereference();
			}
			if (!spec.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value - ((FloatingPointValue)spec).value);
		}

		public override StackValue SubOvf(StackValue ident)
		{
			if (ident.IsManagedReference())
			{
				ident = ident.Dereference();
			}
			if (!ident.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value - ((FloatingPointValue)ident).value);
		}

		public override StackValue SubOvfUn(StackValue i)
		{
			if (i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (!i.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value - ((FloatingPointValue)i).value);
		}

		public override StackValue Mul(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (!reference.IsFloatingPoint() || !reference.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value * ((FloatingPointValue)reference).value);
		}

		public override StackValue MulOvf(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value * ((FloatingPointValue)def).value);
		}

		public override StackValue MulOvfUn(StackValue reference)
		{
			if (reference.IsManagedReference())
			{
				reference = reference.Dereference();
			}
			if (!reference.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value * ((FloatingPointValue)reference).value);
		}

		public override StackValue Div(StackValue v)
		{
			if (v.IsManagedReference())
			{
				v = v.Dereference();
			}
			if (!v.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value / ((FloatingPointValue)v).value);
		}

		public override StackValue DivUn(StackValue res)
		{
			if (res.IsManagedReference())
			{
				res = res.Dereference();
			}
			if (!res.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value / ((FloatingPointValue)res).value);
		}

		public override StackValue Rem(StackValue param)
		{
			if (param.IsManagedReference())
			{
				param = param.Dereference();
			}
			if (!param.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value % ((FloatingPointValue)param).value);
		}

		public override StackValue RemUn(StackValue last)
		{
			if (last.IsManagedReference())
			{
				last = last.Dereference();
			}
			if (!last.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return new FloatingPointValue(value % ((FloatingPointValue)last).value);
		}

		public override StackValue And(StackValue spec)
		{
			throw new InvalidStackOperandException();
		}

		public override StackValue Or(StackValue last)
		{
			throw new InvalidStackOperandException();
		}

		public override StackValue Not()
		{
			throw new InvalidStackOperandException();
		}

		public override StackValue Xor(StackValue instance)
		{
			throw new InvalidStackOperandException();
		}

		public override StackValue Shl(StackValue def)
		{
			throw new InvalidStackOperandException();
		}

		public override StackValue Shr(StackValue spec)
		{
			throw new InvalidStackOperandException();
		}

		public override StackValue ShrUn(StackValue first)
		{
			throw new InvalidStackOperandException();
		}

		internal override StackValue Dereference()
		{
			return this;
		}

		internal override bool EqualTo(StackValue first)
		{
			if (first.IsObject())
			{
				return false;
			}
			if (first.IsManagedReference())
			{
				return ((ManagedReference)first).EqualTo(this);
			}
			StackValue stackValue = first.Dereference();
			if (!stackValue.IsFloatingPoint())
			{
				return false;
			}
			return value == ((FloatingPointValue)stackValue).value;
		}

		internal override bool NotEqualTo(StackValue item)
		{
			if (item.IsObject())
			{
				return false;
			}
			if (!item.IsManagedReference())
			{
				StackValue stackValue = item.Dereference();
				if (!stackValue.IsFloatingPoint())
				{
					return false;
				}
				return value != ((FloatingPointValue)stackValue).value;
			}
			return ((ManagedReference)item).NotEqualTo(this);
		}

		public override bool GreaterOrEqual(StackValue last)
		{
			if (last.IsManagedReference())
			{
				last = last.Dereference();
			}
			if (!last.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value >= ((FloatingPointValue)last).value;
		}

		public override bool GreaterOrEqualUn(StackValue param)
		{
			if (param.IsManagedReference())
			{
				param = param.Dereference();
			}
			if (!param.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value >= ((FloatingPointValue)param).value;
		}

		public override bool GreaterThan(StackValue first)
		{
			if (first.IsManagedReference())
			{
				first = first.Dereference();
			}
			if (!first.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value > ((FloatingPointValue)first).value;
		}

		public override bool GreaterThanUn(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			if (!instance.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value > ((FloatingPointValue)instance).value;
		}

		public override bool LessOrEqual(StackValue key)
		{
			if (key.IsManagedReference())
			{
				key = key.Dereference();
			}
			if (!key.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value <= ((FloatingPointValue)key).value;
		}

		public override bool LessOrEqualUn(StackValue def)
		{
			if (def.IsManagedReference())
			{
				def = def.Dereference();
			}
			if (!def.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value <= ((FloatingPointValue)def).value;
		}

		public override bool LessThan(StackValue instance)
		{
			if (instance.IsManagedReference())
			{
				instance = instance.Dereference();
			}
			if (!instance.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value < ((FloatingPointValue)instance).value;
		}

		public override bool LessThanUn(StackValue ident)
		{
			if (ident.IsManagedReference())
			{
				ident = ident.Dereference();
			}
			if (!ident.IsFloatingPoint())
			{
				throw new InvalidStackOperandException();
			}
			return value < ((FloatingPointValue)ident).value;
		}
	}

	internal enum PrimitiveType : byte
	{

	}

	internal enum TypeCategory : byte
	{

	}

	private class ExporterGetter : Exception
	{
		public ExporterGetter(string info)
			: base(info)
		{
		}
	}

	private class InvalidStackOperandException : Exception
	{
		public InvalidStackOperandException()
		{
		}

		public InvalidStackOperandException(string init)
			: base(init)
		{
		}
	}

	internal class VMInstruction
	{
		internal VMOpCode opCode = (VMOpCode)126;

		internal object operand;

		public override string ToString()
		{
			object obj = opCode;
			if (operand == null)
			{
				return obj.ToString();
			}
			return obj.ToString() + 'H' + operand.ToString();
		}
	}

	internal abstract class ManagedReference : StackValue
	{
		public ManagedReference()
		{
		}

		internal override bool IsManagedReference()
		{
			return true;
		}

		internal abstract IntPtr GetAddress();

		internal abstract void SetTargetValue(StackValue ident);

		internal override bool IsPointer()
		{
			return true;
		}
	}

	internal class LocalReference : ManagedReference
	{
		private MethodInterpreter interpreter;

		internal int localIndex;

		public LocalReference(int v_Z, MethodInterpreter cfg)
		{
			interpreter = cfg;
			localIndex = v_Z;
			kind = (StackValueKind)7;
		}

		internal override void Assign(StackValue instance)
		{
			if (instance is LocalReference)
			{
				interpreter = ((LocalReference)instance).interpreter;
				localIndex = ((LocalReference)instance).localIndex;
				return;
			}
			VMLocal vMLocal = interpreter.methodBody.locals[localIndex];
			if (!(instance is ManagedReference) || (int)(vMLocal.primitiveType & (PrimitiveType)226) <= 0)
			{
				SetTargetValue(instance);
				return;
			}
			StackValue targetValue = (instance as ManagedReference).Dereference();
			SetTargetValue(targetValue);
		}

		internal override void StoreIndirect(StackValue key)
		{
			SetTargetValue(key);
		}

		internal override IntPtr GetAddress()
		{
			throw new NotImplementedException();
		}

		internal override void SetTargetValue(StackValue v)
		{
			interpreter.locals[localIndex] = v;
		}

		internal override object ToObject(Type init)
		{
			if (interpreter.locals[localIndex] != null)
			{
				return Dereference().ToObject(init);
			}
			return null;
		}

		internal override StackValue Dereference()
		{
			if (interpreter.locals[localIndex] == null)
			{
				return new ObjectValue(null);
			}
			return interpreter.locals[localIndex].Dereference();
		}

		internal override bool HoldsNumericValue()
		{
			return Dereference().HoldsNumericValue();
		}

		internal override bool EqualTo(StackValue res)
		{
			if (!res.IsManagedReference())
			{
				return false;
			}
			if (res is LocalReference)
			{
				if (((LocalReference)res).localIndex == localIndex)
				{
					return true;
				}
				return false;
			}
			return false;
		}

		internal override bool NotEqualTo(StackValue v)
		{
			if (v.IsManagedReference())
			{
				if (!(v is LocalReference))
				{
					return true;
				}
				if (((LocalReference)v).localIndex != localIndex)
				{
					return true;
				}
				return false;
			}
			return true;
		}

		internal override bool IsTrue()
		{
			return Dereference().IsTrue();
		}
	}

	internal class ArrayElementReference : ManagedReference
	{
		private Array array;

		internal int elementIndex;

		public ArrayElementReference(int instance_end, Array cfg)
		{
			array = cfg;
			elementIndex = instance_end;
			kind = (StackValueKind)7;
		}

		internal override IntPtr GetAddress()
		{
			throw new NotImplementedException();
		}

		internal override void Assign(StackValue task)
		{
			if (task is ArrayElementReference)
			{
				array = ((ArrayElementReference)task).array;
				elementIndex = ((ArrayElementReference)task).elementIndex;
			}
			else
			{
				SetTargetValue(task);
			}
		}

		internal override void StoreIndirect(StackValue param)
		{
			SetTargetValue(param);
		}

		internal override void SetTargetValue(StackValue res)
		{
			array.SetValue(res.ToObject(null), elementIndex);
		}

		internal override object ToObject(Type i)
		{
			return Dereference().ToObject(i);
		}

		internal override StackValue Dereference()
		{
			return StackValue.CreateForType(array.GetType().GetElementType(), array.GetValue(elementIndex));
		}

		internal override bool HoldsNumericValue()
		{
			return Dereference().HoldsNumericValue();
		}

		internal override bool EqualTo(StackValue param)
		{
			if (param.IsManagedReference())
			{
				if (param is ArrayElementReference)
				{
					ArrayElementReference arrayElementReference = (ArrayElementReference)param;
					if (arrayElementReference.elementIndex != elementIndex)
					{
						return false;
					}
					if (arrayElementReference.array != array)
					{
						return false;
					}
					return true;
				}
				return false;
			}
			return false;
		}

		internal override bool NotEqualTo(StackValue key)
		{
			if (key.IsManagedReference())
			{
				if (key is ArrayElementReference)
				{
					ArrayElementReference arrayElementReference = (ArrayElementReference)key;
					if (arrayElementReference.elementIndex != elementIndex)
					{
						return true;
					}
					if (arrayElementReference.array != array)
					{
						return true;
					}
					return false;
				}
				return true;
			}
			return true;
		}

		internal override bool IsTrue()
		{
			return Dereference().IsTrue();
		}
	}

	internal class FieldReference : ManagedReference
	{
		internal FieldInfo field;

		internal object instance;

		public FieldReference(FieldInfo first, object visitor)
		{
			field = first;
			instance = visitor;
			kind = (StackValueKind)7;
		}

		internal override IntPtr GetAddress()
		{
			throw new NotImplementedException();
		}

		internal override void SetTargetValue(StackValue instance)
		{
			if (this.instance != null && this.instance is StackValue)
			{
				field.SetValue(((StackValue)this.instance).ToObject(null), instance.ToObject(null));
			}
			else
			{
				field.SetValue(this.instance, instance.ToObject(null));
			}
		}

		internal override void Assign(StackValue instance)
		{
			if (!(instance is FieldReference))
			{
				SetTargetValue(instance);
				return;
			}
			field = ((FieldReference)instance).field;
			this.instance = ((FieldReference)instance).instance;
		}

		internal override void StoreIndirect(StackValue init)
		{
			SetTargetValue(init);
		}

		internal override object ToObject(Type setup)
		{
			return Dereference().ToObject(setup);
		}

		internal override StackValue Dereference()
		{
			if (instance == null || !(instance is StackValue))
			{
				return StackValue.CreateForType(field.FieldType, field.GetValue(instance));
			}
			return StackValue.CreateForType(field.FieldType, field.GetValue(((StackValue)instance).ToObject(null)));
		}

		internal override bool HoldsNumericValue()
		{
			return Dereference().HoldsNumericValue();
		}

		internal override bool EqualTo(StackValue reference)
		{
			if (!reference.IsManagedReference())
			{
				return false;
			}
			if (reference is FieldReference)
			{
				FieldReference fieldReference = (FieldReference)reference;
				if (!(fieldReference.field != field))
				{
					if (fieldReference.instance != instance)
					{
						return false;
					}
					return true;
				}
				return false;
			}
			return false;
		}

		internal override bool NotEqualTo(StackValue key)
		{
			if (key.IsManagedReference())
			{
				if (key is FieldReference)
				{
					FieldReference fieldReference = (FieldReference)key;
					if (!(fieldReference.field != field))
					{
						if (fieldReference.instance != instance)
						{
							return true;
						}
						return false;
					}
					return true;
				}
				return true;
			}
			return true;
		}

		internal override bool IsTrue()
		{
			return Dereference().IsTrue();
		}
	}

	internal class ArgumentReference : ManagedReference
	{
		private MethodInterpreter interpreter;

		internal int argumentIndex;

		public ArgumentReference(int positionparam, MethodInterpreter connection)
		{
			interpreter = connection;
			argumentIndex = positionparam;
			kind = (StackValueKind)7;
		}

		internal override IntPtr GetAddress()
		{
			throw new NotImplementedException();
		}

		internal override void Assign(StackValue asset)
		{
			if (asset is ArgumentReference)
			{
				interpreter = ((ArgumentReference)asset).interpreter;
				argumentIndex = ((ArgumentReference)asset).argumentIndex;
			}
			else
			{
				SetTargetValue(asset);
			}
		}

		internal override void StoreIndirect(StackValue value)
		{
			SetTargetValue(value);
		}

		internal override void SetTargetValue(StackValue value)
		{
			interpreter.arguments[argumentIndex] = value;
		}

		internal override object ToObject(Type task)
		{
			if (interpreter.arguments[argumentIndex] == null)
			{
				return null;
			}
			return Dereference().ToObject(task);
		}

		internal override StackValue Dereference()
		{
			if (interpreter.arguments[argumentIndex] != null)
			{
				return interpreter.arguments[argumentIndex].Dereference();
			}
			return new ObjectValue(null);
		}

		internal override bool HoldsNumericValue()
		{
			return Dereference().HoldsNumericValue();
		}

		internal override bool EqualTo(StackValue spec)
		{
			if (spec.IsManagedReference())
			{
				if (spec is ArgumentReference)
				{
					return ((ArgumentReference)spec).argumentIndex == argumentIndex;
				}
				return false;
			}
			return false;
		}

		internal override bool NotEqualTo(StackValue instance)
		{
			if (!instance.IsManagedReference())
			{
				return true;
			}
			if (!(instance is ArgumentReference))
			{
				return true;
			}
			return ((ArgumentReference)instance).argumentIndex != argumentIndex;
		}

		internal override bool IsTrue()
		{
			return Dereference().IsTrue();
		}
	}

	internal class ValueReference : ManagedReference
	{
		private StackValue value;

		private Type valueType;

		public ValueReference(StackValue def, Type attr)
		{
			value = def;
			valueType = attr;
			kind = (StackValueKind)7;
		}

		internal override IntPtr GetAddress()
		{
			throw new NotImplementedException();
		}

		internal override void Assign(StackValue param)
		{
			if (param is ValueReference)
			{
				valueType = ((ValueReference)param).valueType;
				value = ((ValueReference)param).value;
			}
			else
			{
				value.Assign(param);
			}
		}

		internal override void StoreIndirect(StackValue v)
		{
			SetTargetValue(v);
		}

		internal override void SetTargetValue(StackValue setup)
		{
			value = setup;
		}

		internal override object ToObject(Type ident)
		{
			if (value == null)
			{
				return new ObjectValue(null);
			}
			if (!(ident == null) && !(ident == typeof(object)))
			{
				return value.ToObject(ident);
			}
			return value.ToObject(valueType);
		}

		internal override StackValue Dereference()
		{
			if (value != null)
			{
				return value.Dereference();
			}
			return new ObjectValue(null);
		}

		internal override bool HoldsNumericValue()
		{
			return Dereference().HoldsNumericValue();
		}

		internal override bool EqualTo(StackValue task)
		{
			if (!task.IsManagedReference())
			{
				return false;
			}
			if (!(task is ValueReference))
			{
				return false;
			}
			ValueReference valueReference = (ValueReference)task;
			if (!(valueReference.valueType != valueType))
			{
				if (value != null)
				{
					return value.EqualTo(valueReference.value);
				}
				if (valueReference.value != null)
				{
					return false;
				}
				return true;
			}
			return false;
		}

		internal override bool NotEqualTo(StackValue i)
		{
			if (i.IsManagedReference())
			{
				if (!(i is ValueReference))
				{
					return true;
				}
				ValueReference valueReference = (ValueReference)i;
				if (valueReference.valueType != valueType)
				{
					return true;
				}
				if (value == null)
				{
					if (valueReference.value != null)
					{
						return true;
					}
					return false;
				}
				return value.NotEqualTo(valueReference.value);
			}
			return true;
		}

		internal override bool IsTrue()
		{
			return Dereference().IsTrue();
		}
	}

	internal class VMParameter
	{
		public int index;

		public bool isByRef;

		public PrimitiveType primitiveType;
	}

	internal class VMLocal
	{
		public int index;

		public PrimitiveType primitiveType;

		public bool keepsReference;

		public Type advisorGetter = typeof(object);
	}

	internal class ExceptionBlock
	{
		public int tryStart;

		public int tryEnd;

		public ExceptionHandler handler;
	}

	internal class ExceptionHandler
	{
		public int handlerStart;

		public int handlerEnd;

		public byte fieldGetter;

		public Type catchType;

		public int filterStart;

		public int handlerKind;
	}

	internal class VMMethodBody
	{
		internal MethodBase method;

		internal List<VMInstruction> instructions;

		internal VMParameter[] parameters;

		internal List<VMLocal> locals;

		internal List<ExceptionBlock> exceptionBlocks;
	}

	private class FieldRefArgument
	{
		internal FieldInfo field;

		internal int argumentIndex;

		public FieldRefArgument(FieldInfo asset, int previouscol)
		{
			field = asset;
			argumentIndex = previouscol;
		}
	}

	private class FieldRefCallSignature
	{
		private List<FieldRefArgument> fieldRefArguments = new List<FieldRefArgument>();

		private MethodBase method;

		public FieldRefCallSignature(MethodBase spec, List<FieldRefArgument> counter)
		{
			fieldRefArguments = counter;
			method = spec;
		}

		public FieldRefCallSignature(MethodBase instance, FieldRefArgument[] ivk)
		{
			fieldRefArguments.AddRange(ivk);
		}

		public override bool Equals(object value)
		{
			FieldRefCallSignature fieldRefCallSignature = value as FieldRefCallSignature;
			if (value == null)
			{
				return false;
			}
			if (method != fieldRefCallSignature.method)
			{
				return false;
			}
			if (fieldRefArguments.Count != fieldRefCallSignature.fieldRefArguments.Count)
			{
				return false;
			}
			for (int i = 0; i < fieldRefArguments.Count; i++)
			{
				if (!(fieldRefArguments[i].field != fieldRefCallSignature.fieldRefArguments[i].field))
				{
					if (fieldRefArguments[i].argumentIndex != fieldRefCallSignature.fieldRefArguments[i].argumentIndex)
					{
						return false;
					}
					continue;
				}
				return false;
			}
			return true;
		}

		public override int GetHashCode()
		{
			int num = method.GetHashCode();
			foreach (FieldRefArgument fieldRefArgument in fieldRefArguments)
			{
				int num2 = fieldRefArgument.field.GetHashCode() + fieldRefArgument.argumentIndex;
				num = (num ^ num2) + num2;
			}
			return num;
		}

		public FieldRefArgument GetFieldRefArgument(int idxvar1)
		{
			foreach (FieldRefArgument fieldRefArgument in fieldRefArguments)
			{
				if (fieldRefArgument.argumentIndex == idxvar1)
				{
					return fieldRefArgument;
				}
			}
			return null;
		}

		public bool IsFieldRefArgument(int flags_init)
		{
			foreach (FieldRefArgument fieldRefArgument in fieldRefArguments)
			{
				if (fieldRefArgument.argumentIndex == flags_init)
				{
					return true;
				}
			}
			return false;
		}
	}

	private delegate object MethodInvoker(object target, object[] paramters);

	private delegate object BoxedValueCloner(object target);

	private delegate void InitBlockDelegate(IntPtr a, byte b, int c);

	private delegate void CopyBlockDelegate(IntPtr s, IntPtr t, uint c);

	internal class MethodInterpreter
	{
		[Serializable]
		[CompilerGenerated]
		private sealed class HandlerSortClosure
		{
			public static readonly HandlerSortClosure _003C_003E9 = new HandlerSortClosure();

			public static Comparison<ExceptionBlock> _003C_003E9__12_0;

			internal int CompareHandlerStart(ExceptionBlock x, ExceptionBlock y)
			{
				return x.handler.handlerStart.CompareTo(y.handler.handlerStart);
			}
		}

		internal VMMethodBody methodBody;

		internal StackValue[] arguments = new StackValue[0];

		internal StackValue[] locals = new StackValue[0];

		internal EvaluationStack evaluationStack = new EvaluationStack();

		internal StackValue returnValue;

		internal Exception currentException;

		internal List<IntPtr> localAllocations;

		private int instructionPointer;

		private int currentInstructionIndex;

		private int pendingHandlerIndex = -1;

		private object currentOperand;

		private bool leaveRequested;

		private bool endFilterReached;

		private bool endFinallyReached;

		private bool filterResult;

		private static Dictionary<Type, int> sizeOfCache;

		private static Dictionary<object, StackValue> valuesByKey = new Dictionary<object, StackValue>();

		private static Dictionary<MethodBase, MethodInvoker> callInvokers = new Dictionary<MethodBase, MethodInvoker>();

		private static Dictionary<MethodBase, MethodInvoker> callvirtInvokers = new Dictionary<MethodBase, MethodInvoker>();

		private static Dictionary<FieldRefCallSignature, MethodInvoker> callFieldRefInvokers = new Dictionary<FieldRefCallSignature, MethodInvoker>();

		private static Dictionary<FieldRefCallSignature, MethodInvoker> callvirtFieldRefInvokers = new Dictionary<FieldRefCallSignature, MethodInvoker>();

		private static Dictionary<FieldRefCallSignature, MethodInvoker> constructorFieldRefInvokers = new Dictionary<FieldRefCallSignature, MethodInvoker>();

		private static Dictionary<Type, BoxedValueCloner> boxedValueCloners;

		private static InitBlockDelegate initBlockDelegate;

		private static CopyBlockDelegate copyBlockDelegate;

		internal void Run()
		{
			bool first = false;
			RunInstructions(ref first);
		}

		internal void Cleanup()
		{
			evaluationStack.Clear();
			locals = null;
			if (localAllocations == null)
			{
				return;
			}
			foreach (IntPtr localAllocation in localAllocations)
			{
				try
				{
					Marshal.FreeHGlobal(localAllocation);
				}
				catch
				{
				}
			}
			localAllocations.Clear();
			localAllocations = null;
		}

		internal void RunInstructions(ref bool first)
		{
			while (true)
			{
				if (instructionPointer > -2)
				{
					if (leaveRequested)
					{
						leaveRequested = false;
						int num = currentInstructionIndex;
						int num2 = instructionPointer;
						RunFinallyHandlers(currentInstructionIndex, instructionPointer);
						instructionPointer = num2;
						currentInstructionIndex = num;
					}
					if (!endFinallyReached)
					{
						if (endFilterReached)
						{
							break;
						}
						currentInstructionIndex = instructionPointer;
						VMInstruction vMInstruction = methodBody.instructions[instructionPointer];
						currentOperand = vMInstruction.operand;
						try
						{
							ExecuteInstruction(vMInstruction);
						}
						catch (Exception innerException)
						{
							if (innerException is TargetInvocationException)
							{
								TargetInvocationException ex = (TargetInvocationException)innerException;
								if (ex.InnerException != null)
								{
									innerException = ex.InnerException;
								}
							}
							currentException = innerException;
							first = true;
							evaluationStack.Clear();
							int num3 = currentInstructionIndex;
							ExceptionBlock exceptionBlock = FindCatchHandler(num3, innerException);
							List<ExceptionBlock> list = FindFilterHandlers(num3, addcaller: false);
							List<ExceptionBlock> list2 = new List<ExceptionBlock>();
							if (exceptionBlock != null)
							{
								list2.Add(exceptionBlock);
							}
							if (list != null && list.Count > 0)
							{
								list2.AddRange(list);
							}
							list2.Sort((ExceptionBlock x, ExceptionBlock y) => x.handler.handlerStart.CompareTo(y.handler.handlerStart));
							ExceptionBlock exceptionBlock2 = null;
							foreach (ExceptionBlock item in list2)
							{
								if (item.handler.handlerKind != 0)
								{
									evaluationStack.Push(new ObjectValue(innerException));
									currentInstructionIndex = item.handler.filterStart;
									instructionPointer = currentInstructionIndex;
									Run();
									if (filterResult)
									{
										filterResult = false;
										exceptionBlock2 = item;
										break;
									}
									continue;
								}
								exceptionBlock2 = item;
								break;
							}
							if (exceptionBlock2 == null)
							{
								throw innerException;
							}
							pendingHandlerIndex = exceptionBlock2.handler.handlerStart;
							RunFinallyAndFaultHandlers(num3, exceptionBlock2.handler.handlerStart);
							if (pendingHandlerIndex >= 0)
							{
								evaluationStack.Push(new ObjectValue(innerException));
								currentInstructionIndex = pendingHandlerIndex;
								instructionPointer = currentInstructionIndex;
								pendingHandlerIndex = -1;
								Run();
							}
							return;
						}
						instructionPointer++;
						continue;
					}
					endFinallyReached = false;
					return;
				}
				evaluationStack.Clear();
				return;
			}
			endFilterReached = false;
		}

		internal void RunFinallyAndFaultHandlers(int info_Position, int pol_amount)
		{
			if (methodBody.exceptionBlocks == null)
			{
				return;
			}
			foreach (ExceptionBlock exceptionBlock in methodBody.exceptionBlocks)
			{
				if ((exceptionBlock.handler.handlerKind == 4 || exceptionBlock.handler.handlerKind == 2) && exceptionBlock.handler.handlerStart >= info_Position && exceptionBlock.handler.handlerEnd <= pol_amount)
				{
					currentInstructionIndex = exceptionBlock.handler.handlerStart;
					instructionPointer = currentInstructionIndex;
					bool first = false;
					RunInstructions(ref first);
					if (first)
					{
						break;
					}
				}
			}
		}

		internal void RunFinallyHandlers(int row_instance, int selection_max)
		{
			if (methodBody.exceptionBlocks == null)
			{
				return;
			}
			foreach (ExceptionBlock exceptionBlock in methodBody.exceptionBlocks)
			{
				if (exceptionBlock.handler.handlerKind == 2 && exceptionBlock.handler.handlerStart >= row_instance && exceptionBlock.handler.handlerEnd <= selection_max)
				{
					currentInstructionIndex = exceptionBlock.handler.handlerStart;
					instructionPointer = currentInstructionIndex;
					bool first = false;
					RunInstructions(ref first);
					if (first)
					{
						break;
					}
				}
			}
		}

		internal ExceptionBlock FindCatchHandler(int config_ID, Exception visitor)
		{
			ExceptionBlock exceptionBlock = null;
			if (methodBody.exceptionBlocks != null)
			{
				foreach (ExceptionBlock exceptionBlock2 in methodBody.exceptionBlocks)
				{
					if (exceptionBlock2.handler.handlerKind == 0 && (exceptionBlock2.handler.catchType == visitor.GetType() || (exceptionBlock2.handler.catchType != null && (exceptionBlock2.handler.catchType.FullName == visitor.GetType().FullName || exceptionBlock2.handler.catchType.FullName == typeof(object).FullName || exceptionBlock2.handler.catchType.FullName == typeof(Exception).FullName))) && config_ID >= exceptionBlock2.tryStart && config_ID <= exceptionBlock2.tryEnd)
					{
						if (exceptionBlock == null)
						{
							exceptionBlock = exceptionBlock2;
						}
						else if (exceptionBlock2.handler.handlerStart < exceptionBlock.handler.handlerStart)
						{
							exceptionBlock = exceptionBlock2;
						}
					}
				}
			}
			return exceptionBlock;
		}

		internal List<ExceptionBlock> FindFilterHandlers(int idx_instance, bool addcaller)
		{
			if (methodBody.exceptionBlocks == null)
			{
				return null;
			}
			List<ExceptionBlock> list = new List<ExceptionBlock>();
			foreach (ExceptionBlock exceptionBlock in methodBody.exceptionBlocks)
			{
				if ((exceptionBlock.handler.handlerKind & 1) == 1 && idx_instance >= exceptionBlock.tryStart && idx_instance <= exceptionBlock.tryEnd)
				{
					list.Add(exceptionBlock);
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			return list;
		}

		private unsafe void ExecuteInstruction(VMInstruction instance)
		{
			switch (instance.opCode)
			{
			case (VMOpCode)0:
			{
				int metadataToken = (int)currentOperand;
				FieldInfo fieldInfo = typeof(ReactorVirtualMachine).Module.ResolveField(metadataToken);
				object key = evaluationStack.Pop().ToObject(fieldInfo.FieldType);
				StackValue param = evaluationStack.Pop();
				object obj5 = param.ToObject(null);
				if (obj5 == null)
				{
					Type key2 = fieldInfo.DeclaringType;
					if (key2.IsByRef)
					{
						key2 = key2.GetElementType();
					}
					if (!key2.IsValueType)
					{
						throw new NullReferenceException();
					}
					obj5 = Activator.CreateInstance(key2);
					if (param is LocalReference)
					{
						((ManagedReference)param).SetTargetValue(StackValue.CreateForType(key2, obj5));
					}
				}
				fieldInfo.SetValue(obj5, key);
				break;
			}
			case (VMOpCode)1:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI8());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new Int64Value(*(long*)(void*)intPtr, (PrimitiveType)7));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)2:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					if (IntPtr.Size == 8)
					{
						long num = *(long*)(void*)intPtr;
						evaluationStack.Push(new NativeIntValue(num, (PrimitiveType)12));
					}
					else
					{
						int metadataToken = *(int*)(void*)intPtr;
						evaluationStack.Push(new NativeIntValue(metadataToken, (PrimitiveType)12));
					}
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)3:
				evaluationStack.Push(arguments[(int)currentOperand]);
				break;
			case (VMOpCode)4:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.Sub(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)5:
				evaluationStack.Pop();
				break;
			case (VMOpCode)6:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI8());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)7:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI2());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)8:
			{
				StackValue param = evaluationStack.Pop();
				if (param != null && param.IsTrue())
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)10:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(double), key));
				break;
			}
			case (VMOpCode)11:
				evaluationStack.Push(new FloatingPointValue((double)currentOperand));
				break;
			case (VMOpCode)12:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 == null || numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue2.ShrUn(numericValue));
				break;
			}
			case (VMOpCode)13:
				if ((AsNumericValue(evaluationStack.Peek()) ?? throw new ArithmeticException(((VMMessage)0/*cast due to .constrained prefix*/).ToString())) is FloatingPointValue floatingPointValue)
				{
					if (double.IsNaN(floatingPointValue.value))
					{
						throw new OverflowException(((VMMessage)2/*cast due to .constrained prefix*/).ToString());
					}
					if (double.IsInfinity(floatingPointValue.value))
					{
						throw new OverflowException(((VMMessage)1/*cast due to .constrained prefix*/).ToString());
					}
				}
				break;
			case (VMOpCode)14:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).LessOrEqual(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)15:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.MulOvfUn(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)16:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfIUn());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)17:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).LessThanUn(param))
				{
					evaluationStack.Push(new Int32Value(1));
				}
				else
				{
					evaluationStack.Push(new Int32Value(0));
				}
				break;
			}
			case (VMOpCode)18:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU2Un());
				break;
			}
			case (VMOpCode)19:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.SubOvfUn(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)20:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfI4());
				break;
			}
			case (VMOpCode)21:
				instructionPointer = (int)currentOperand - 1;
				leaveRequested = true;
				break;
			case (VMOpCode)22:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsManagedReference())
				{
					object key = param.ToObject(null);
					param = ((key != null) ? StackValue.CreateForType(key.GetType(), key) : new ObjectValue(null));
					evaluationStack.Push(param);
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)23:
			{
				if (strings.Count != 0)
				{
					evaluationStack.Push(new StringValue(strings[(int)currentOperand]));
					break;
				}
				Module module = typeof(ReactorVirtualMachine).Module;
				evaluationStack.Push(new StringValue(module.ResolveString((int)currentOperand | 0x70000000)));
				break;
			}
			case (VMOpCode)24:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvI2();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)25:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvU1());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new Int32Value(*(byte*)(void*)intPtr, (PrimitiveType)2));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)26:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				StackValue stackValue2 = evaluationStack.Pop();
				NumericValue numericValue2 = AsNumericValue(stackValue2);
				if (numericValue2 != null && numericValue != null)
				{
					if (numericValue2.GreaterThanUn(param))
					{
						instructionPointer = (int)currentOperand - 1;
					}
				}
				else if (param.NotEqualTo(stackValue2))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)27:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU1Un());
				break;
			}
			case (VMOpCode)28:
			{
				NumericValue numericValue = evaluationStack.Pop() as NumericValue;
				IntPtr intPtr = ToPointer(evaluationStack.Pop());
				IntPtr intPtr2 = ToPointer(evaluationStack.Pop());
				if (intPtr != IntPtr.Zero && intPtr2 != IntPtr.Zero)
				{
					uint asUInt = numericValue.ToUInt32().bits.asUInt32;
					CopyBlock(intPtr2, intPtr, asUInt);
				}
				break;
			}
			case (VMOpCode)29:
			{
				StackValue param = evaluationStack.Pop();
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)30:
			{
				int metadataToken = (int)currentOperand;
				typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				Array array = (Array)evaluationStack.Pop().ToObject(null);
				evaluationStack.Push(new ArrayElementReference(numericValue.ToInt32().bits.asInt32, array));
				break;
			}
			case (VMOpCode)31:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.Not());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)33:
			{
				StackValue param = evaluationStack.Pop();
				bool num2 = AsNumericValue(evaluationStack.Pop()).LessThanUn(param);
				if (num2)
				{
					evaluationStack.Push(new Int32Value(1));
				}
				else
				{
					evaluationStack.Push(new Int32Value(0));
				}
				if (num2)
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)34:
				filterResult = (bool)evaluationStack.Pop().ToObject(typeof(bool));
				endFilterReached = true;
				break;
			case (VMOpCode)35:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvR8());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new FloatingPointValue(*(double*)(void*)intPtr, (PrimitiveType)10));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)36:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(int), key));
				break;
			}
			case (VMOpCode)37:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 == null || numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue2.Mul(numericValue));
				break;
			}
			case (VMOpCode)38:
				if (evaluationStack.Pop().NotEqualTo(evaluationStack.Pop()))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			case (VMOpCode)39:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(IntPtr), key));
				break;
			}
			case (VMOpCode)40:
				evaluationStack.Push(new ArgumentReference((int)currentOperand, this));
				break;
			case (VMOpCode)41:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU1());
				break;
			}
			case (VMOpCode)42:
				throw (Exception)evaluationStack.Pop().ToObject(null);
			case (VMOpCode)43:
				InvokeMethod(deletekey: true);
				break;
			case (VMOpCode)44:
			{
				bool flag = false;
				StackValue param = evaluationStack.Pop();
				if (param == null || !param.IsTrue())
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)45:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfI1Un());
				break;
			}
			case (VMOpCode)47:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI4());
					break;
				}
				if (numericValue == null || !numericValue.IsNativeInt())
				{
					throw new InvalidStackOperandException();
				}
				IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
				evaluationStack.Push(new Int32Value(*(int*)(void*)intPtr, (PrimitiveType)5));
				break;
			}
			case (VMOpCode)48:
				evaluationStack.Push(new LocalReference((int)currentOperand, this));
				break;
			case (VMOpCode)49:
			{
				int metadataToken = (int)currentOperand;
				FieldInfo fieldInfo = typeof(ReactorVirtualMachine).Module.ResolveField(metadataToken);
				evaluationStack.Push(new FieldReference(fieldInfo, null));
				break;
			}
			case (VMOpCode)50:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU4());
				break;
			}
			case (VMOpCode)52:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).GreaterOrEqual(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)53:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null && numericValue2 != null)
				{
					evaluationStack.Push(numericValue.Xor(numericValue2));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)54:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(sbyte), key));
				break;
			}
			case (VMOpCode)57:
				break;
			case (VMOpCode)58:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfUUn());
				break;
			}
			case (VMOpCode)59:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = (NumericValue)evaluationStack.Pop();
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.SubOvf(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)60:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU2());
				break;
			}
			case (VMOpCode)61:
				throw currentException;
			case (VMOpCode)62:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(byte), key));
				break;
			}
			case (VMOpCode)63:
				instructionPointer = (int)currentOperand - 1;
				break;
			case (VMOpCode)64:
				evaluationStack.Push(new ObjectValue(null));
				break;
			case (VMOpCode)65:
				evaluationStack.Push(new Int32Value((int)currentOperand));
				break;
			case (VMOpCode)66:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				object key = evaluationStack.Pop().Dereference().ToObject(key2);
				StackValue param = StackValue.CreateForType(key2, key);
				evaluationStack.Push(param);
				break;
			}
			case (VMOpCode)67:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				StackValue stackValue2 = evaluationStack.Pop();
				NumericValue numericValue2 = AsNumericValue(stackValue2);
				if (numericValue2 != null && numericValue != null)
				{
					if (numericValue2.GreaterThanUn(param))
					{
						evaluationStack.Push(new Int32Value(1));
					}
					else
					{
						evaluationStack.Push(new Int32Value(0));
					}
				}
				else if (!param.NotEqualTo(stackValue2))
				{
					evaluationStack.Push(new Int32Value(0));
				}
				else
				{
					evaluationStack.Push(new Int32Value(1));
				}
				break;
			}
			case (VMOpCode)69:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).GreaterOrEqualUn(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)70:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				Array obj6 = (Array)evaluationStack.Pop().ToObject(null);
				object key = obj6.GetValue(numericValue.ToInt32().bits.asInt32);
				Type key2 = obj6.GetType().GetElementType();
				evaluationStack.Push(StackValue.CreateForType(key2, key));
				break;
			}
			case (VMOpCode)71:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvRUn());
				break;
			}
			case (VMOpCode)72:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null && numericValue2 != null)
				{
					evaluationStack.Push(numericValue.And(numericValue2));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)73:
			{
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType((int)currentOperand);
				object key = evaluationStack.Pop().ToObject(key2);
				if (key == null)
				{
					key = Activator.CreateInstance(key2);
				}
				evaluationStack.Push(new ObjectValue(StackValue.CreateForType(key2, CloneBoxedValue(key))));
				break;
			}
			case (VMOpCode)74:
				evaluationStack.Push(new FloatingPointValue((float)currentOperand));
				break;
			case (VMOpCode)75:
			{
				int metadataToken = (int)currentOperand;
				if (!methodBody.method.IsStatic)
				{
					arguments[metadataToken] = ConvertToPrimitiveType(evaluationStack.Pop(), methodBody.parameters[metadataToken - 1].primitiveType);
				}
				else
				{
					arguments[metadataToken] = ConvertToPrimitiveType(evaluationStack.Pop(), methodBody.parameters[metadataToken].primitiveType);
				}
				break;
			}
			case (VMOpCode)76:
			{
				int metadataToken = (int)currentOperand;
				FieldInfo fieldInfo = typeof(ReactorVirtualMachine).Module.ResolveField(metadataToken);
				object key = evaluationStack.Pop().ToObject(null);
				evaluationStack.Push(StackValue.CreateForType(fieldInfo.FieldType, fieldInfo.GetValue(key)));
				break;
			}
			case (VMOpCode)78:
			{
				IntPtr intPtr = Marshal.AllocHGlobal((evaluationStack.Pop() as NumericValue).ToInt32().bits.asInt32);
				if (localAllocations == null)
				{
					localAllocations = new List<IntPtr>();
				}
				localAllocations.Add(intPtr);
				evaluationStack.Push(new NativeIntValue(intPtr));
				break;
			}
			case (VMOpCode)79:
				evaluationStack.Push(evaluationStack.Peek());
				break;
			case (VMOpCode)80:
				evaluationStack.Push(new Int64Value((long)currentOperand));
				break;
			case (VMOpCode)81:
			{
				object key = evaluationStack.Pop().ToObject(null);
				StackValue param = null;
				if (valuesByKey.TryGetValue(key, out param))
				{
					evaluationStack.Push(param);
				}
				else
				{
					evaluationStack.Push(new ObjectValue(null));
				}
				break;
			}
			case (VMOpCode)82:
				endFinallyReached = true;
				break;
			case (VMOpCode)83:
			{
				int metadataToken = (int)currentOperand;
				FieldInfo fieldInfo = typeof(ReactorVirtualMachine).Module.ResolveField(metadataToken);
				evaluationStack.Push(StackValue.CreateForType(fieldInfo.FieldType, fieldInfo.GetValue(null)));
				break;
			}
			case (VMOpCode)84:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU8Un());
				break;
			}
			case (VMOpCode)85:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvU2());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new Int32Value(*(ushort*)(void*)intPtr, (PrimitiveType)4));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)86:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfI2());
				break;
			}
			case (VMOpCode)87:
			{
				StackValue stackValue4 = evaluationStack.Pop();
				StackValue param = evaluationStack.Pop();
				if (stackValue4.EqualTo(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)88:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfU());
				break;
			}
			case (VMOpCode)89:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvR4());
				break;
			}
			case (VMOpCode)91:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.Rem(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)92:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvI4();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)94:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(ushort), key));
				break;
			}
			case (VMOpCode)95:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 == null || numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue2.Div(numericValue));
				break;
			}
			case (VMOpCode)96:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvR4());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new FloatingPointValue(*(float*)(void*)intPtr, (PrimitiveType)9));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)97:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfI2Un());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)98:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).LessThan(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)99:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvI();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)100:
			{
				int metadataToken = (int)currentOperand;
				ConstructorInfo constructorInfo = (ConstructorInfo)typeof(ReactorVirtualMachine).Module.ResolveMethod(metadataToken);
				ParameterInfo[] parameters = constructorInfo.GetParameters();
				object[] array2 = new object[parameters.Length];
				StackValue[] array3 = new StackValue[parameters.Length];
				List<FieldRefArgument> list = null;
				FieldRefCallSignature fieldRefCallSignature = null;
				for (int i = 0; i < parameters.Length; i++)
				{
					StackValue param = evaluationStack.Pop();
					Type key2 = parameters[parameters.Length - 1 - i].ParameterType;
					object obj5 = null;
					bool flag = false;
					if (key2.IsByRef && param is FieldReference fieldReference)
					{
						if (list == null)
						{
							list = new List<FieldRefArgument>();
						}
						list.Add(new FieldRefArgument(fieldReference.field, i));
						obj5 = fieldReference.instance;
						if (obj5 is StackValue)
						{
							param = obj5 as StackValue;
						}
						else
						{
							flag = true;
						}
					}
					if (!flag)
					{
						if (param != null)
						{
							obj5 = param.ToObject(key2);
						}
						if (obj5 == null)
						{
							if (key2.IsByRef)
							{
								key2 = key2.GetElementType();
							}
							if (key2.IsValueType)
							{
								obj5 = Activator.CreateInstance(key2);
								if (param is LocalReference)
								{
									((ManagedReference)param).SetTargetValue(StackValue.CreateForType(key2, obj5));
								}
							}
						}
					}
					array3[array2.Length - 1 - i] = param;
					array2[array2.Length - 1 - i] = obj5;
				}
				MethodInvoker methodInvoker = null;
				if (list != null)
				{
					fieldRefCallSignature = new FieldRefCallSignature(constructorInfo, list);
					methodInvoker = GetFieldRefConstructorInvoker(constructorInfo, containsmap: true, fieldRefCallSignature);
				}
				object key = null;
				key = ((methodInvoker == null) ? constructorInfo.Invoke(array2) : methodInvoker(null, array2));
				for (int j = 0; j < parameters.Length; j++)
				{
					if (!parameters[j].ParameterType.IsByRef || (fieldRefCallSignature != null && fieldRefCallSignature.IsFieldRefArgument(j)))
					{
						continue;
					}
					if (!array3[j].IsNativeInt())
					{
						if (array3[j] is LocalReference)
						{
							array3[j].Assign(StackValue.CreateForType(parameters[j].ParameterType.GetElementType(), array2[j]));
						}
						else
						{
							array3[j].Assign(StackValue.CreateForType(parameters[j].ParameterType, array2[j]));
						}
					}
					else
					{
						((NativeIntValue)array3[j]).AssignOrStoreIndirect(StackValue.CreateForType(parameters[j].ParameterType, array2[j]));
					}
				}
				evaluationStack.Push(StackValue.CreateForType(constructorInfo.DeclaringType, key));
				break;
			}
			case (VMOpCode)101:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvU4());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new Int32Value(*(uint*)(void*)intPtr, (PrimitiveType)6));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)102:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.AddOvf(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)103:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvR8();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)104:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null && numericValue2 != null)
				{
					evaluationStack.Push(numericValue.Or(numericValue2));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)105:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvU2());
				break;
			}
			case (VMOpCode)106:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfI());
				break;
			}
			case (VMOpCode)107:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.Add(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)108:
			{
				StackValue param = evaluationStack.Pop();
				object key = evaluationStack.Pop().ToObject(null);
				valuesByKey[key] = param;
				break;
			}
			case (VMOpCode)109:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).LessOrEqualUn(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)110:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 == null || numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue2.MulOvf(numericValue));
				break;
			}
			case (VMOpCode)111:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(uint), key));
				break;
			}
			case (VMOpCode)112:
			{
				int metadataToken = (int)currentOperand;
				Module module = typeof(ReactorVirtualMachine).Module;
				object key = null;
				try
				{
					key = module.ResolveType(metadataToken);
				}
				catch
				{
					try
					{
						key = module.ResolveMethod(metadataToken);
					}
					catch
					{
						try
						{
							key = module.ResolveField(metadataToken);
							goto end_IL_1e62;
						}
						catch
						{
							key = module.ResolveMember(metadataToken);
							goto end_IL_1e62;
						}
						end_IL_1e62:;
					}
				}
				evaluationStack.Push(new ObjectValue(key));
				break;
			}
			case (VMOpCode)114:
			{
				int metadataToken = (int)currentOperand;
				uint asUInt = (uint)SizeOf(typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken));
				evaluationStack.Push(new Int32Value(asUInt, (PrimitiveType)6));
				break;
			}
			case (VMOpCode)115:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(long), key));
				break;
			}
			case (VMOpCode)116:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfI8Un());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)118:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfI8());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)119:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvI1();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)123:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).GreaterThan(param))
				{
					instructionPointer = (int)currentOperand - 1;
				}
				break;
			}
			case (VMOpCode)124:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvR4();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)51:
			case (VMOpCode)56:
			case (VMOpCode)68:
			case (VMOpCode)113:
			case (VMOpCode)120:
			case (VMOpCode)125:
				throw new InvalidStackOperandException();
			case (VMOpCode)126:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI1());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)127:
			{
				StackValue param = evaluationStack.Pop();
				if (!AsNumericValue(evaluationStack.Pop()).LessThan(param))
				{
					evaluationStack.Push(new Int32Value(0));
				}
				else
				{
					evaluationStack.Push(new Int32Value(1));
				}
				break;
			}
			case (VMOpCode)129:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvU());
				break;
			}
			case (VMOpCode)130:
				evaluationStack.Push(((NumericValue)evaluationStack.Pop()).Neg());
				break;
			case (VMOpCode)131:
				evaluationStack.Push(evaluationStack.Pop().Dereference());
				break;
			case (VMOpCode)132:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				if (!(evaluationStack.Pop() is ManagedReference managedReference))
				{
					throw new InvalidStackOperandException();
				}
				if (key2.IsValueType)
				{
					object key = Activator.CreateInstance(key2);
					managedReference.SetTargetValue(StackValue.CreateForType(key2, key));
				}
				else
				{
					managedReference.SetTargetValue(new ObjectValue(null));
				}
				break;
			}
			case (VMOpCode)133:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param != null && param.IsManagedReference() && numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvI2());
					break;
				}
				if (numericValue != null && numericValue.IsNativeInt())
				{
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new Int32Value(*(short*)(void*)intPtr, (PrimitiveType)3));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)134:
			{
				int metadataToken = (int)currentOperand;
				FieldInfo fieldInfo = typeof(ReactorVirtualMachine).Module.ResolveField(metadataToken);
				object key = evaluationStack.Pop().ToObject(fieldInfo.FieldType);
				fieldInfo.SetValue(null, key);
				break;
			}
			case (VMOpCode)135:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfU4Un());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)137:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 == null || numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue2.DivUn(numericValue));
				break;
			}
			case (VMOpCode)138:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.AddOvfUn(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)139:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvU4());
				break;
			}
			case (VMOpCode)140:
			{
				int[] array4 = (int[])currentOperand;
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				long num = numericValue.ToInt64().bits.asInt64;
				if ((num < 0L || numericValue.IsFloatingPoint()) && IntPtr.Size == 4)
				{
					num = (int)num;
				}
				if (numericValue.IsInt32())
				{
					Int32Value int32Value = (Int32Value)numericValue;
					if (int32Value.primitiveType == (PrimitiveType)6)
					{
						num = int32Value.bits.asUInt32;
					}
				}
				if (num < array4.Length && num >= 0L)
				{
					instructionPointer = array4[num] - 1;
				}
				break;
			}
			case (VMOpCode)141:
				InvokeMethod(deletekey: false);
				break;
			case (VMOpCode)142:
				instructionPointer = -3;
				if (evaluationStack.GetCount() > 0)
				{
					returnValue = evaluationStack.Pop();
				}
				break;
			case (VMOpCode)143:
			{
				int metadataToken = (int)currentOperand;
				locals[metadataToken] = ConvertToPrimitiveType(evaluationStack.Pop(), methodBody.locals[metadataToken].primitiveType, methodBody.locals[metadataToken].keepsReference);
				break;
			}
			case (VMOpCode)144:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.RemUn(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)145:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfI4Un());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)146:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(param);
				if (param == null || !param.IsManagedReference() || numericValue == null)
				{
					if (numericValue == null || !numericValue.IsNativeInt())
					{
						throw new InvalidStackOperandException();
					}
					IntPtr intPtr = ((NativeIntValue)numericValue).ToIntPtr();
					evaluationStack.Push(new Int32Value(*(sbyte*)(void*)intPtr, (PrimitiveType)1));
				}
				else
				{
					evaluationStack.Push(numericValue.ConvI1());
				}
				break;
			}
			case (VMOpCode)147:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(short), key));
				break;
			}
			case (VMOpCode)148:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvU8());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)149:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvI());
				break;
			}
			case (VMOpCode)150:
			{
				int metadataToken = (int)currentOperand;
				FieldInfo fieldInfo = typeof(ReactorVirtualMachine).Module.ResolveField(metadataToken);
				StackValue stackValue3 = evaluationStack.Pop();
				stackValue3.Dereference();
				object key = stackValue3.ToObject(null);
				evaluationStack.Push(new FieldReference(fieldInfo, key));
				break;
			}
			case (VMOpCode)151:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				object key = ((evaluationStack.Pop() as ManagedReference) ?? throw new InvalidStackOperandException()).ToObject(key2);
				StackValue param;
				if (key != null)
				{
					if (key2.IsValueType)
					{
						key = CloneBoxedValue(key);
					}
					param = StackValue.CreateForType(key2, key);
				}
				else if (key2.IsValueType)
				{
					key = Activator.CreateInstance(key2);
					param = StackValue.CreateForType(key2, key);
				}
				else
				{
					param = new ObjectValue(null);
				}
				evaluationStack.Push(param);
				break;
			}
			case (VMOpCode)152:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvI4());
				break;
			}
			case (VMOpCode)153:
			{
				StackValue param = evaluationStack.Pop();
				if (param.IsNumericValue())
				{
					param = ((NumericValue)param).ConvI8();
				}
				evaluationStack.Pop().StoreIndirect(param);
				break;
			}
			case (VMOpCode)154:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvOvfI1());
				break;
			}
			case (VMOpCode)155:
			{
				StackValue param = evaluationStack.Pop();
				if (AsNumericValue(evaluationStack.Pop()).GreaterThan(param))
				{
					evaluationStack.Push(new Int32Value(1));
				}
				else
				{
					evaluationStack.Push(new Int32Value(0));
				}
				break;
			}
			case (VMOpCode)157:
			{
				int metadataToken = (int)currentOperand;
				Type elementType = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				Array array = Array.CreateInstance(elementType, numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(new ObjectValue(array));
				break;
			}
			case (VMOpCode)158:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				StackValue param = evaluationStack.Pop();
				object key = param.ToObject(null);
				if (key == null)
				{
					evaluationStack.Push(new ObjectValue(null));
				}
				else if (!key2.IsAssignableFrom(key.GetType()))
				{
					evaluationStack.Push(new ObjectValue(null));
				}
				else
				{
					evaluationStack.Push(param);
				}
				break;
			}
			case (VMOpCode)32:
			case (VMOpCode)46:
			case (VMOpCode)90:
			case (VMOpCode)128:
			case (VMOpCode)136:
			case (VMOpCode)159:
				break;
			case (VMOpCode)160:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.Shr(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)122:
			case (VMOpCode)162:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				StackValue param = evaluationStack.Pop();
				object key = param.ToObject(key2);
				if (key == null)
				{
					if (key2.IsValueType)
					{
						key = Activator.CreateInstance(key2);
						param = StackValue.CreateForType(key2, key);
					}
					else
					{
						param = new ObjectValue(null);
					}
				}
				else
				{
					if (key2.IsValueType)
					{
						key = CloneBoxedValue(key);
					}
					param = StackValue.CreateForType(key2, key);
				}
				((evaluationStack.Pop() as ManagedReference) ?? throw new InvalidStackOperandException()).Assign(param);
				break;
			}
			case (VMOpCode)163:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				((Array)evaluationStack.Pop().ToObject(null)).SetValue(param.ToObject(key2), numericValue.ToInt32().bits.asInt32);
				break;
			}
			case (VMOpCode)164:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				NumericValue numericValue2 = AsNumericValue(evaluationStack.Pop());
				if (numericValue2 != null && numericValue != null)
				{
					evaluationStack.Push(numericValue2.Shl(numericValue));
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)165:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(typeof(float), key));
				break;
			}
			case (VMOpCode)166:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvU1());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)55:
			case (VMOpCode)167:
			{
				int metadataToken = (int)currentOperand;
				Module module = typeof(ReactorVirtualMachine).Module;
				evaluationStack.Push(new NativeIntValue(module.ResolveMethod(metadataToken).MethodHandle.GetFunctionPointer()));
				break;
			}
			case (VMOpCode)168:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue == null)
				{
					throw new InvalidStackOperandException();
				}
				evaluationStack.Push(numericValue.ConvR8());
				break;
			}
			case (VMOpCode)169:
			{
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				if (numericValue != null)
				{
					evaluationStack.Push(numericValue.ConvOvfU8());
					break;
				}
				throw new InvalidStackOperandException();
			}
			case (VMOpCode)9:
			case (VMOpCode)77:
			case (VMOpCode)93:
			case (VMOpCode)117:
			case (VMOpCode)121:
			case (VMOpCode)156:
			case (VMOpCode)161:
			case (VMOpCode)170:
			{
				StackValue param = evaluationStack.Pop();
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				Array obj = (Array)evaluationStack.Pop().ToObject(null);
				Type key2 = obj.GetType().GetElementType();
				obj.SetValue(param.ToObject(key2), numericValue.ToInt32().bits.asInt32);
				break;
			}
			case (VMOpCode)171:
			{
				int metadataToken = (int)currentOperand;
				Type key2 = typeof(ReactorVirtualMachine).Module.ResolveType(metadataToken);
				NumericValue numericValue = AsNumericValue(evaluationStack.Pop());
				object key = ((Array)evaluationStack.Pop().ToObject(null)).GetValue(numericValue.ToInt32().bits.asInt32);
				evaluationStack.Push(StackValue.CreateForType(key2, key));
				break;
			}
			case (VMOpCode)172:
			{
				Array array = (Array)evaluationStack.Pop().ToObject(null);
				evaluationStack.Push(new Int32Value(array.Length, (PrimitiveType)5));
				break;
			}
			case (VMOpCode)173:
			{
				StackValue stackValue = UnwrapEnum(evaluationStack.Pop());
				StackValue param = UnwrapEnum(evaluationStack.Pop());
				if (stackValue.EqualTo(param))
				{
					evaluationStack.Push(new Int32Value(1));
				}
				else
				{
					evaluationStack.Push(new Int32Value(0));
				}
				break;
			}
			case (VMOpCode)174:
			{
				StackValue param = locals[(int)currentOperand];
				evaluationStack.Push(param);
				break;
			}
			case (VMOpCode)175:
			{
				NumericValue numericValue = evaluationStack.Pop() as NumericValue;
				NumericValue numericValue2 = evaluationStack.Pop() as NumericValue;
				IntPtr intPtr = ToPointer(evaluationStack.Pop());
				if (intPtr != IntPtr.Zero)
				{
					byte asByte = numericValue2.ToByte().bits.asByte;
					uint asUInt = numericValue.ToUInt32().bits.asUInt32;
					InitBlock(intPtr, asByte, (int)asUInt);
				}
				break;
			}
			}
		}

		private StackValue ConvertToPrimitiveType(StackValue i, PrimitiveType vis, bool validatehelper = false)
		{
			if (!validatehelper && i.IsManagedReference())
			{
				i = i.Dereference();
			}
			if (!i.IsInt32())
			{
				if (i.IsInt64())
				{
					return ((Int64Value)i).ConvertTo(vis);
				}
				if (i.IsFloatingPoint())
				{
					return ((FloatingPointValue)i).ConvertTo(vis);
				}
				if (i.IsNativeInt())
				{
					return ((NativeIntValue)i).ConvertTo(vis);
				}
				return i;
			}
			return ((Int32Value)i).ConvertTo(vis);
		}

		private StackValue GetLocal(int ID_key)
		{
			return locals[ID_key];
		}

		private void PopIntoLocal(int task_Low)
		{
			SetLocal(task_Low, evaluationStack.Pop());
		}

		private static int SizeOf(Type var1)
		{
			if (sizeOfCache == null)
			{
				sizeOfCache = new Dictionary<Type, int>();
			}
			try
			{
				int value = 0;
				if (!sizeOfCache.TryGetValue(var1, out value))
				{
					DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(int), Type.EmptyTypes, restrictedSkipVisibility: true);
					ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
					iLGenerator.Emit(OpCodes.Sizeof, var1);
					iLGenerator.Emit(OpCodes.Ret);
					value = (int)dynamicMethod.Invoke(null, null);
					sizeOfCache[var1] = value;
					return value;
				}
				return value;
			}
			catch
			{
				return 0;
			}
		}

		private void SetLocal(int remove_INFOAt, StackValue cont)
		{
			locals[remove_INFOAt] = ConvertToPrimitiveType(cont, methodBody.locals[remove_INFOAt].primitiveType, methodBody.locals[remove_INFOAt].keepsReference);
		}

		private static NumericValue AsNumericValue(StackValue init)
		{
			NumericValue numericValue = init as NumericValue;
			if (numericValue == null && init.IsManagedReference())
			{
				numericValue = init.Dereference() as NumericValue;
			}
			return numericValue;
		}

		private void InvokeMethod(bool deletekey)
		{
			int metadataToken = (int)currentOperand;
			MethodBase methodBase = typeof(ReactorVirtualMachine).Module.ResolveMethod(metadataToken);
			MethodInfo methodInfo = methodBase as MethodInfo;
			ParameterInfo[] parameters = methodBase.GetParameters();
			object[] array = new object[parameters.Length];
			StackValue[] array2 = new StackValue[parameters.Length];
			List<FieldRefArgument> list = null;
			FieldRefCallSignature fieldRefCallSignature = null;
			for (int i = 0; i < parameters.Length; i++)
			{
				StackValue stackValue = evaluationStack.Pop();
				Type type = parameters[parameters.Length - 1 - i].ParameterType;
				object obj = null;
				bool flag = false;
				if (type.IsByRef && stackValue is FieldReference fieldReference)
				{
					if (list == null)
					{
						list = new List<FieldRefArgument>();
					}
					list.Add(new FieldRefArgument(fieldReference.field, i));
					obj = fieldReference.instance;
					if (!(obj is StackValue))
					{
						flag = true;
					}
					else
					{
						stackValue = obj as StackValue;
					}
				}
				if (!flag)
				{
					if (stackValue != null)
					{
						obj = stackValue.ToObject(type);
					}
					if (obj == null)
					{
						if (type.IsByRef)
						{
							type = type.GetElementType();
						}
						if (type.IsValueType)
						{
							obj = Activator.CreateInstance(type);
							if (stackValue is LocalReference)
							{
								((ManagedReference)stackValue).SetTargetValue(StackValue.CreateForType(type, obj));
							}
						}
					}
				}
				array2[array.Length - 1 - i] = stackValue;
				array[array.Length - 1 - i] = obj;
			}
			MethodInvoker methodInvoker = null;
			if (list != null)
			{
				fieldRefCallSignature = new FieldRefCallSignature(methodBase, list);
				methodInvoker = GetFieldRefMethodInvoker(methodBase, deletekey, fieldRefCallSignature);
			}
			else if (methodInfo != null && methodInfo.ReturnType.IsByRef)
			{
				methodInvoker = GetMethodInvoker(methodBase, deletekey);
			}
			object obj2 = null;
			StackValue stackValue2 = null;
			if (!methodBase.IsStatic)
			{
				stackValue2 = evaluationStack.Pop();
				if (stackValue2 != null)
				{
					obj2 = stackValue2.ToObject(methodBase.DeclaringType);
				}
				if (obj2 == null)
				{
					Type type2 = methodBase.DeclaringType;
					if (type2.IsByRef)
					{
						type2 = type2.GetElementType();
					}
					if (!type2.IsValueType)
					{
						throw new NullReferenceException();
					}
					obj2 = Activator.CreateInstance(type2);
					if (stackValue2 is LocalReference)
					{
						((ManagedReference)stackValue2).SetTargetValue(StackValue.CreateForType(type2, obj2));
					}
				}
			}
			object obj3 = null;
			obj3 = ((methodInvoker != null) ? methodInvoker(obj2, array) : methodBase.Invoke(obj2, array));
			for (int j = 0; j < parameters.Length; j++)
			{
				if (!parameters[j].ParameterType.IsByRef || (fieldRefCallSignature != null && fieldRefCallSignature.IsFieldRefArgument(j)))
				{
					continue;
				}
				if (!array2[j].IsNativeInt())
				{
					if (!(array2[j] is LocalReference))
					{
						array2[j].Assign(StackValue.CreateForType(parameters[j].ParameterType, array[j]));
					}
					else
					{
						array2[j].Assign(StackValue.CreateForType(parameters[j].ParameterType.GetElementType(), array[j]));
					}
				}
				else
				{
					((NativeIntValue)array2[j]).AssignOrStoreIndirect(StackValue.CreateForType(parameters[j].ParameterType, array[j]));
				}
			}
			if (methodInfo != null && methodInfo.ReturnType != typeof(void))
			{
				evaluationStack.Push(StackValue.CreateForType(methodInfo.ReturnType, obj3));
			}
		}

		private static MethodInvoker GetMethodInvoker(MethodBase last, bool usevisitor)
		{
			MethodInvoker value = null;
			if (!usevisitor)
			{
				if (callvirtInvokers.TryGetValue(last, out value))
				{
					return value;
				}
			}
			else if (callInvokers.TryGetValue(last, out value))
			{
				return value;
			}
			MethodInfo methodInfo = last as MethodInfo;
			DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(object), new Type[2]
			{
				typeof(object),
				typeof(object[])
			}, restrictedSkipVisibility: true);
			ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
			ParameterInfo[] parameters = last.GetParameters();
			Type[] array = new Type[parameters.Length];
			for (int i = 0; i < array.Length; i++)
			{
				if (parameters[i].ParameterType.IsByRef)
				{
					array[i] = parameters[i].ParameterType.GetElementType();
				}
				else
				{
					array[i] = parameters[i].ParameterType;
				}
			}
			int num = array.Length;
			if (last.DeclaringType.IsValueType)
			{
				num++;
			}
			LocalBuilder[] array2 = new LocalBuilder[num];
			for (int j = 0; j < array.Length; j++)
			{
				array2[j] = iLGenerator.DeclareLocal(array[j]);
			}
			if (last.DeclaringType.IsValueType)
			{
				array2[^1] = iLGenerator.DeclareLocal(last.DeclaringType.MakeByRefType());
			}
			for (int k = 0; k < array.Length; k++)
			{
				iLGenerator.Emit(OpCodes.Ldarg_1);
				EmitLdcI4(iLGenerator, k);
				iLGenerator.Emit(OpCodes.Ldelem_Ref);
				if (array[k].IsValueType)
				{
					iLGenerator.Emit(OpCodes.Unbox_Any, array[k]);
				}
				else if (array[k] != typeof(object))
				{
					iLGenerator.Emit(OpCodes.Castclass, array[k]);
				}
				iLGenerator.Emit(OpCodes.Stloc, array2[k]);
			}
			if (!last.IsStatic)
			{
				iLGenerator.Emit(OpCodes.Ldarg_0);
				if (!last.DeclaringType.IsValueType)
				{
					iLGenerator.Emit(OpCodes.Castclass, last.DeclaringType);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Unbox, last.DeclaringType);
					iLGenerator.Emit(OpCodes.Stloc, array2[^1]);
					iLGenerator.Emit(OpCodes.Ldloc_S, array2[^1]);
				}
			}
			for (int l = 0; l < array.Length; l++)
			{
				if (!parameters[l].ParameterType.IsByRef)
				{
					iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Ldloca_S, array2[l]);
				}
			}
			if (usevisitor)
			{
				if (methodInfo != null)
				{
					iLGenerator.EmitCall(OpCodes.Call, methodInfo, null);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Call, last as ConstructorInfo);
				}
			}
			else if (methodInfo != null)
			{
				iLGenerator.EmitCall(OpCodes.Callvirt, methodInfo, null);
			}
			else
			{
				iLGenerator.Emit(OpCodes.Callvirt, last as ConstructorInfo);
			}
			if (!(methodInfo == null) && !(methodInfo.ReturnType == typeof(void)))
			{
				if (!methodInfo.ReturnType.IsByRef)
				{
					if (methodInfo.ReturnType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, methodInfo.ReturnType);
					}
				}
				else
				{
					Type elementType = methodInfo.ReturnType.GetElementType();
					if (!elementType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Ldind_Ref, elementType);
					}
					else
					{
						iLGenerator.Emit(OpCodes.Ldobj, elementType);
					}
					if (elementType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, elementType);
					}
				}
			}
			else
			{
				iLGenerator.Emit(OpCodes.Ldnull);
			}
			for (int m = 0; m < array.Length; m++)
			{
				if (parameters[m].ParameterType.IsByRef)
				{
					iLGenerator.Emit(OpCodes.Ldarg_1);
					EmitLdcI4(iLGenerator, m);
					iLGenerator.Emit(OpCodes.Ldloc, array2[m]);
					if (array2[m].LocalType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
					}
					iLGenerator.Emit(OpCodes.Stelem_Ref);
				}
			}
			iLGenerator.Emit(OpCodes.Ret);
			MethodInvoker methodInvoker = (MethodInvoker)dynamicMethod.CreateDelegate(typeof(MethodInvoker));
			if (usevisitor)
			{
				callInvokers.Add(last, methodInvoker);
			}
			else
			{
				callvirtInvokers.Add(last, methodInvoker);
			}
			return methodInvoker;
		}

		private static MethodInvoker GetFieldRefMethodInvoker(MethodBase v, bool nob, FieldRefCallSignature consumer)
		{
			MethodInvoker value = null;
			if (!nob)
			{
				if (callvirtFieldRefInvokers.TryGetValue(consumer, out value))
				{
					return value;
				}
			}
			else if (callFieldRefInvokers.TryGetValue(consumer, out value))
			{
				return value;
			}
			MethodInfo methodInfo = v as MethodInfo;
			DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(object), new Type[2]
			{
				typeof(object),
				typeof(object[])
			}, typeof(ReactorVirtualMachine), skipVisibility: true);
			ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
			ParameterInfo[] parameters = v.GetParameters();
			Type[] array = new Type[parameters.Length];
			for (int i = 0; i < array.Length; i++)
			{
				if (parameters[i].ParameterType.IsByRef)
				{
					array[i] = parameters[i].ParameterType.GetElementType();
				}
				else
				{
					array[i] = parameters[i].ParameterType;
				}
			}
			int num = array.Length;
			if (v.DeclaringType.IsValueType)
			{
				num++;
			}
			LocalBuilder[] array2 = new LocalBuilder[num];
			for (int j = 0; j < array.Length; j++)
			{
				if (!consumer.IsFieldRefArgument(j))
				{
					array2[j] = iLGenerator.DeclareLocal(array[j]);
				}
				else
				{
					array2[j] = iLGenerator.DeclareLocal(typeof(object));
				}
			}
			if (v.DeclaringType.IsValueType)
			{
				array2[^1] = iLGenerator.DeclareLocal(v.DeclaringType.MakeByRefType());
			}
			for (int k = 0; k < array.Length; k++)
			{
				iLGenerator.Emit(OpCodes.Ldarg_1);
				EmitLdcI4(iLGenerator, k);
				iLGenerator.Emit(OpCodes.Ldelem_Ref);
				if (!consumer.IsFieldRefArgument(k))
				{
					if (array[k].IsValueType)
					{
						iLGenerator.Emit(OpCodes.Unbox_Any, array[k]);
					}
					else if (array[k] != typeof(object))
					{
						iLGenerator.Emit(OpCodes.Castclass, array[k]);
					}
				}
				iLGenerator.Emit(OpCodes.Stloc, array2[k]);
			}
			if (!v.IsStatic)
			{
				iLGenerator.Emit(OpCodes.Ldarg_0);
				if (v.DeclaringType.IsValueType)
				{
					iLGenerator.Emit(OpCodes.Unbox, v.DeclaringType);
					iLGenerator.Emit(OpCodes.Stloc, array2[^1]);
					iLGenerator.Emit(OpCodes.Ldloc_S, array2[^1]);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Castclass, v.DeclaringType);
				}
			}
			for (int l = 0; l < array.Length; l++)
			{
				if (consumer.IsFieldRefArgument(l))
				{
					FieldRefArgument fieldRefArgument = consumer.GetFieldRefArgument(l);
					if (fieldRefArgument.field.IsStatic)
					{
						iLGenerator.Emit(OpCodes.Ldsflda, fieldRefArgument.field);
					}
					else if (!fieldRefArgument.field.DeclaringType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
						iLGenerator.Emit(OpCodes.Castclass, fieldRefArgument.field.DeclaringType);
						iLGenerator.Emit(OpCodes.Ldflda, fieldRefArgument.field);
					}
					else
					{
						iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
						iLGenerator.Emit(OpCodes.Unbox, fieldRefArgument.field.DeclaringType);
						iLGenerator.Emit(OpCodes.Ldflda, fieldRefArgument.field);
					}
				}
				else if (!parameters[l].ParameterType.IsByRef)
				{
					iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Ldloca_S, array2[l]);
				}
			}
			if (nob)
			{
				if (methodInfo != null)
				{
					iLGenerator.EmitCall(OpCodes.Call, methodInfo, null);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Call, v as ConstructorInfo);
				}
			}
			else if (!(methodInfo != null))
			{
				iLGenerator.Emit(OpCodes.Callvirt, v as ConstructorInfo);
			}
			else
			{
				iLGenerator.EmitCall(OpCodes.Callvirt, methodInfo, null);
			}
			if (!(methodInfo == null) && !(methodInfo.ReturnType == typeof(void)))
			{
				if (!methodInfo.ReturnType.IsByRef)
				{
					if (methodInfo.ReturnType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, methodInfo.ReturnType);
					}
				}
				else
				{
					Type elementType = methodInfo.ReturnType.GetElementType();
					if (elementType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Ldobj, elementType);
					}
					else
					{
						iLGenerator.Emit(OpCodes.Ldind_Ref, elementType);
					}
					if (elementType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, elementType);
					}
				}
			}
			else
			{
				iLGenerator.Emit(OpCodes.Ldnull);
			}
			for (int m = 0; m < array.Length; m++)
			{
				if (!parameters[m].ParameterType.IsByRef)
				{
					continue;
				}
				if (!consumer.IsFieldRefArgument(m))
				{
					iLGenerator.Emit(OpCodes.Ldarg_1);
					EmitLdcI4(iLGenerator, m);
					iLGenerator.Emit(OpCodes.Ldloc, array2[m]);
					if (array2[m].LocalType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
					}
					iLGenerator.Emit(OpCodes.Stelem_Ref);
					continue;
				}
				FieldRefArgument fieldRefArgument2 = consumer.GetFieldRefArgument(m);
				if (fieldRefArgument2.field.IsStatic)
				{
					iLGenerator.Emit(OpCodes.Ldarg_1);
					EmitLdcI4(iLGenerator, m);
					iLGenerator.Emit(OpCodes.Ldsfld, fieldRefArgument2.field);
					if (fieldRefArgument2.field.FieldType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
					}
					iLGenerator.Emit(OpCodes.Stelem_Ref);
				}
				else
				{
					iLGenerator.Emit(OpCodes.Ldarg_1);
					EmitLdcI4(iLGenerator, m);
					iLGenerator.Emit(OpCodes.Ldloc, array2[m]);
					if (array2[m].LocalType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
					}
					iLGenerator.Emit(OpCodes.Stelem_Ref);
				}
			}
			iLGenerator.Emit(OpCodes.Ret);
			MethodInvoker methodInvoker = (MethodInvoker)dynamicMethod.CreateDelegate(typeof(MethodInvoker));
			if (!nob)
			{
				callvirtFieldRefInvokers.Add(consumer, methodInvoker);
			}
			else
			{
				callFieldRefInvokers.Add(consumer, methodInvoker);
			}
			return methodInvoker;
		}

		private static MethodInvoker GetFieldRefConstructorInvoker(MethodBase setup, bool containsmap, FieldRefCallSignature filter)
		{
			MethodInvoker value = null;
			if (constructorFieldRefInvokers.TryGetValue(filter, out value))
			{
				return value;
			}
			ConstructorInfo constructorInfo = setup as ConstructorInfo;
			DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(object), new Type[2]
			{
				typeof(object),
				typeof(object[])
			}, typeof(ReactorVirtualMachine), skipVisibility: true);
			ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
			ParameterInfo[] parameters = setup.GetParameters();
			Type[] array = new Type[parameters.Length];
			for (int i = 0; i < array.Length; i++)
			{
				if (!parameters[i].ParameterType.IsByRef)
				{
					array[i] = parameters[i].ParameterType;
				}
				else
				{
					array[i] = parameters[i].ParameterType.GetElementType();
				}
			}
			int num = array.Length;
			if (setup.DeclaringType.IsValueType)
			{
				num++;
			}
			LocalBuilder[] array2 = new LocalBuilder[num];
			for (int j = 0; j < array.Length; j++)
			{
				if (!filter.IsFieldRefArgument(j))
				{
					array2[j] = iLGenerator.DeclareLocal(array[j]);
				}
				else
				{
					array2[j] = iLGenerator.DeclareLocal(typeof(object));
				}
			}
			if (setup.DeclaringType.IsValueType)
			{
				array2[^1] = iLGenerator.DeclareLocal(setup.DeclaringType.MakeByRefType());
			}
			for (int k = 0; k < array.Length; k++)
			{
				iLGenerator.Emit(OpCodes.Ldarg_1);
				EmitLdcI4(iLGenerator, k);
				iLGenerator.Emit(OpCodes.Ldelem_Ref);
				if (!filter.IsFieldRefArgument(k))
				{
					if (!array[k].IsValueType)
					{
						if (array[k] != typeof(object))
						{
							iLGenerator.Emit(OpCodes.Castclass, array[k]);
						}
					}
					else
					{
						iLGenerator.Emit(OpCodes.Unbox_Any, array[k]);
					}
				}
				iLGenerator.Emit(OpCodes.Stloc, array2[k]);
			}
			for (int l = 0; l < array.Length; l++)
			{
				if (!filter.IsFieldRefArgument(l))
				{
					if (!parameters[l].ParameterType.IsByRef)
					{
						iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
					}
					else
					{
						iLGenerator.Emit(OpCodes.Ldloca_S, array2[l]);
					}
					continue;
				}
				FieldRefArgument fieldRefArgument = filter.GetFieldRefArgument(l);
				if (!fieldRefArgument.field.IsStatic)
				{
					if (fieldRefArgument.field.DeclaringType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
						iLGenerator.Emit(OpCodes.Unbox, fieldRefArgument.field.DeclaringType);
						iLGenerator.Emit(OpCodes.Ldflda, fieldRefArgument.field);
					}
					else
					{
						iLGenerator.Emit(OpCodes.Ldloc, array2[l]);
						iLGenerator.Emit(OpCodes.Castclass, fieldRefArgument.field.DeclaringType);
						iLGenerator.Emit(OpCodes.Ldflda, fieldRefArgument.field);
					}
				}
				else
				{
					iLGenerator.Emit(OpCodes.Ldsflda, fieldRefArgument.field);
				}
			}
			iLGenerator.Emit(OpCodes.Newobj, setup as ConstructorInfo);
			if (constructorInfo.DeclaringType.IsValueType)
			{
				iLGenerator.Emit(OpCodes.Box, constructorInfo.DeclaringType);
			}
			for (int m = 0; m < array.Length; m++)
			{
				if (!parameters[m].ParameterType.IsByRef)
				{
					continue;
				}
				if (filter.IsFieldRefArgument(m))
				{
					FieldRefArgument fieldRefArgument2 = filter.GetFieldRefArgument(m);
					if (!fieldRefArgument2.field.IsStatic)
					{
						iLGenerator.Emit(OpCodes.Ldarg_1);
						EmitLdcI4(iLGenerator, m);
						iLGenerator.Emit(OpCodes.Ldloc, array2[m]);
						if (array2[m].LocalType.IsValueType)
						{
							iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
						}
						iLGenerator.Emit(OpCodes.Stelem_Ref);
					}
					else
					{
						iLGenerator.Emit(OpCodes.Ldarg_1);
						EmitLdcI4(iLGenerator, m);
						iLGenerator.Emit(OpCodes.Ldsfld, fieldRefArgument2.field);
						if (fieldRefArgument2.field.FieldType.IsValueType)
						{
							iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
						}
						iLGenerator.Emit(OpCodes.Stelem_Ref);
					}
				}
				else
				{
					iLGenerator.Emit(OpCodes.Ldarg_1);
					EmitLdcI4(iLGenerator, m);
					iLGenerator.Emit(OpCodes.Ldloc, array2[m]);
					if (array2[m].LocalType.IsValueType)
					{
						iLGenerator.Emit(OpCodes.Box, array2[m].LocalType);
					}
					iLGenerator.Emit(OpCodes.Stelem_Ref);
				}
			}
			iLGenerator.Emit(OpCodes.Ret);
			MethodInvoker methodInvoker = (MethodInvoker)dynamicMethod.CreateDelegate(typeof(MethodInvoker));
			constructorFieldRefInvokers.Add(filter, methodInvoker);
			return methodInvoker;
		}

		private static void EmitLdcI4(ILGenerator spec, int attr_Z)
		{
			switch (attr_Z)
			{
			case -1:
				spec.Emit(OpCodes.Ldc_I4_M1);
				return;
			case 0:
				spec.Emit(OpCodes.Ldc_I4_0);
				return;
			case 1:
				spec.Emit(OpCodes.Ldc_I4_1);
				return;
			case 2:
				spec.Emit(OpCodes.Ldc_I4_2);
				return;
			case 3:
				spec.Emit(OpCodes.Ldc_I4_3);
				return;
			case 4:
				spec.Emit(OpCodes.Ldc_I4_4);
				return;
			case 5:
				spec.Emit(OpCodes.Ldc_I4_5);
				return;
			case 6:
				spec.Emit(OpCodes.Ldc_I4_6);
				return;
			case 7:
				spec.Emit(OpCodes.Ldc_I4_7);
				return;
			case 8:
				spec.Emit(OpCodes.Ldc_I4_8);
				return;
			}
			if (attr_Z > -129 && attr_Z < 128)
			{
				spec.Emit(OpCodes.Ldc_I4_S, (sbyte)attr_Z);
			}
			else
			{
				spec.Emit(OpCodes.Ldc_I4, attr_Z);
			}
		}

		private static StackValue UnwrapEnum(StackValue v)
		{
			if (v.Dereference().IsObject())
			{
				object obj = v.ToObject(null);
				if (obj != null && obj.GetType().IsEnum)
				{
					Type underlyingType = Enum.GetUnderlyingType(obj.GetType());
					object connection = Convert.ChangeType(obj, underlyingType);
					StackValue stackValue = AsUnwrappedNumericValue(StackValue.CreateForType(underlyingType, connection));
					if (stackValue != null)
					{
						return stackValue as NumericValue;
					}
				}
			}
			return v;
		}

		private static NumericValue AsUnwrappedNumericValue(StackValue task)
		{
			NumericValue numericValue = task as NumericValue;
			if (numericValue == null && task.IsManagedReference())
			{
				numericValue = task.Dereference() as NumericValue;
			}
			return numericValue;
		}

		private static IntPtr ToPointer(StackValue var1)
		{
			if (var1 == null)
			{
				return IntPtr.Zero;
			}
			if (!var1.IsNativeInt())
			{
				if (var1.IsManagedReference())
				{
					ManagedReference managedReference = (ManagedReference)var1;
					try
					{
						return managedReference.GetAddress();
					}
					catch
					{
					}
				}
				object obj2 = var1.ToObject(typeof(IntPtr));
				if (obj2 == null || !(obj2.GetType() == typeof(IntPtr)))
				{
					throw new InvalidStackOperandException();
				}
				return (IntPtr)obj2;
			}
			return ((NativeIntValue)var1).ToIntPtr();
		}

		private static object CloneBoxedValue(object value)
		{
			if (boxedValueCloners == null)
			{
				boxedValueCloners = new Dictionary<Type, BoxedValueCloner>();
			}
			if (value == null)
			{
				return null;
			}
			try
			{
				Type type = value.GetType();
				if (!boxedValueCloners.TryGetValue(type, out var value2))
				{
					DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(object), new Type[1] { typeof(object) }, restrictedSkipVisibility: true);
					ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
					iLGenerator.Emit(OpCodes.Ldarg_0);
					iLGenerator.Emit(OpCodes.Unbox_Any, type);
					iLGenerator.Emit(OpCodes.Box, type);
					iLGenerator.Emit(OpCodes.Ret);
					BoxedValueCloner boxedValueCloner = (BoxedValueCloner)dynamicMethod.CreateDelegate(typeof(BoxedValueCloner));
					boxedValueCloners.Add(type, boxedValueCloner);
					return boxedValueCloner(value);
				}
				return value2(value);
			}
			catch
			{
				return null;
			}
		}

		private static void InitBlock(IntPtr init, byte vis_size, int consumer_max)
		{
			if (initBlockDelegate == null)
			{
				DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(void), new Type[3]
				{
					typeof(IntPtr),
					typeof(byte),
					typeof(int)
				}, typeof(ReactorVirtualMachine), skipVisibility: true);
				ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
				iLGenerator.Emit(OpCodes.Ldarg_0);
				iLGenerator.Emit(OpCodes.Ldarg_1);
				iLGenerator.Emit(OpCodes.Ldarg_2);
				iLGenerator.Emit(OpCodes.Initblk);
				iLGenerator.Emit(OpCodes.Ret);
				initBlockDelegate = (InitBlockDelegate)dynamicMethod.CreateDelegate(typeof(InitBlockDelegate));
			}
			initBlockDelegate(init, vis_size, consumer_max);
		}

		private static void CopyBlock(IntPtr var1, IntPtr reg, uint no__field)
		{
			if (copyBlockDelegate == null)
			{
				DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, typeof(void), new Type[3]
				{
					typeof(IntPtr),
					typeof(IntPtr),
					typeof(uint)
				}, typeof(ReactorVirtualMachine), skipVisibility: true);
				ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
				iLGenerator.Emit(OpCodes.Ldarg_0);
				iLGenerator.Emit(OpCodes.Ldarg_1);
				iLGenerator.Emit(OpCodes.Ldarg_2);
				iLGenerator.Emit(OpCodes.Cpblk);
				iLGenerator.Emit(OpCodes.Ret);
				copyBlockDelegate = (CopyBlockDelegate)dynamicMethod.CreateDelegate(typeof(CopyBlockDelegate));
			}
			copyBlockDelegate(var1, reg, no__field);
		}
	}

	internal enum VMOpCode : byte
	{

	}

	internal enum StackValueKind : byte
	{

	}

	internal abstract class StackValue
	{
		internal StackValueKind kind;

		public StackValue()
		{
		}

		internal bool IsObject()
		{
			return kind == (StackValueKind)0;
		}

		internal bool IsInt32()
		{
			return kind == (StackValueKind)1;
		}

		internal bool IsNativeInt()
		{
			if (kind != (StackValueKind)3)
			{
				return kind == (StackValueKind)4;
			}
			return true;
		}

		internal bool IsInt64()
		{
			return kind == (StackValueKind)2;
		}

		internal bool IsFloatingPoint()
		{
			return kind == (StackValueKind)5;
		}

		internal bool IsString()
		{
			return kind == (StackValueKind)6;
		}

		internal virtual bool IsManagedReference()
		{
			return false;
		}

		internal virtual bool IsPointer()
		{
			return false;
		}

		internal abstract void StoreIndirect(StackValue setup);

		internal virtual bool IsNumericValue()
		{
			return false;
		}

		internal StackValue(StackValueKind config)
		{
			kind = config;
		}

		internal abstract object ToObject(Type res);

		internal abstract bool EqualTo(StackValue last);

		internal abstract bool NotEqualTo(StackValue ident);

		internal abstract bool IsTrue();

		internal abstract StackValue Dereference();

		internal virtual bool HoldsNumericValue()
		{
			return false;
		}

		internal abstract void Assign(StackValue var1);

		internal static TypeCategory GetTypeCategory(Type info)
		{
			Type type = info;
			if (type != null)
			{
				if (type.IsByRef)
				{
					type = type.GetElementType();
				}
				if (!(type == typeof(string)))
				{
					if (type == typeof(byte))
					{
						return (TypeCategory)2;
					}
					if (!(type == typeof(sbyte)))
					{
						if (!(type == typeof(short)))
						{
							if (type == typeof(ushort))
							{
								return (TypeCategory)4;
							}
							if (type == typeof(int))
							{
								return (TypeCategory)5;
							}
							if (type == typeof(uint))
							{
								return (TypeCategory)6;
							}
							if (!(type == typeof(long)))
							{
								if (!(type == typeof(ulong)))
								{
									if (type == typeof(float))
									{
										return (TypeCategory)9;
									}
									if (type == typeof(double))
									{
										return (TypeCategory)10;
									}
									if (type == typeof(bool))
									{
										return (TypeCategory)11;
									}
									if (!(type == typeof(IntPtr)))
									{
										if (!(type == typeof(UIntPtr)))
										{
											if (type == typeof(char))
											{
												return (TypeCategory)15;
											}
											if (!(type == typeof(object)))
											{
												if (type.IsEnum)
												{
													return (TypeCategory)16;
												}
												return (TypeCategory)17;
											}
											return (TypeCategory)0;
										}
										return (TypeCategory)13;
									}
									return (TypeCategory)12;
								}
								return (TypeCategory)8;
							}
							return (TypeCategory)7;
						}
						return (TypeCategory)3;
					}
					return (TypeCategory)1;
				}
				return (TypeCategory)14;
			}
			return (TypeCategory)18;
		}

		internal static StackValue CreateForType(Type key, object connection)
		{
			TypeCategory typeCategory = GetTypeCategory(key);
			TypeCategory typeCategory2 = (TypeCategory)18;
			if (connection != null)
			{
				typeCategory2 = GetTypeCategory(connection.GetType());
			}
			StackValue stackValue = null;
			switch (typeCategory)
			{
			case (TypeCategory)0:
				stackValue = ((typeCategory2 != (TypeCategory)15) ? FromObject(connection) : new ObjectValue(connection));
				goto default;
			case (TypeCategory)1:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)2 => new Int32Value((sbyte)(byte)connection, (PrimitiveType)1),
					(TypeCategory)1 => new Int32Value((sbyte)connection, (PrimitiveType)1),
					(TypeCategory)15 => new Int32Value((sbyte)(char)connection, (PrimitiveType)1),
					(TypeCategory)11 => (bool)connection ? new Int32Value(1, (PrimitiveType)1) : new Int32Value(0, (PrimitiveType)1),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)2:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)2 => new Int32Value((byte)connection, (PrimitiveType)2),
					(TypeCategory)1 => new Int32Value((byte)(sbyte)connection, (PrimitiveType)2),
					(TypeCategory)15 => new Int32Value((byte)(char)connection, (PrimitiveType)2),
					(TypeCategory)11 => (bool)connection ? new Int32Value(1, (PrimitiveType)2) : new Int32Value(0, (PrimitiveType)2),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)3:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int32Value((short)(char)connection, (PrimitiveType)3),
					(TypeCategory)11 => ((bool)connection) ? new Int32Value(1, (PrimitiveType)3) : new Int32Value(0, (PrimitiveType)3),
					(TypeCategory)3 => new Int32Value((short)connection, (PrimitiveType)3),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)4:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int32Value((char)connection, (PrimitiveType)4),
					(TypeCategory)11 => ((bool)connection) ? new Int32Value(1, (PrimitiveType)4) : new Int32Value(0, (PrimitiveType)4),
					(TypeCategory)4 => new Int32Value((ushort)connection, (PrimitiveType)4),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)5:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int32Value((char)connection, (PrimitiveType)5),
					(TypeCategory)11 => (bool)connection ? new Int32Value(1, (PrimitiveType)5) : new Int32Value(0, (PrimitiveType)5),
					(TypeCategory)5 => new Int32Value((int)connection, (PrimitiveType)5),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)6:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int32Value((uint)(char)connection, (PrimitiveType)6),
					(TypeCategory)11 => (bool)connection ? new Int32Value(1u, (PrimitiveType)6) : new Int32Value(0u, (PrimitiveType)6),
					(TypeCategory)6 => new Int32Value((uint)connection, (PrimitiveType)6),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)7:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int64Value((char)connection, (PrimitiveType)7),
					(TypeCategory)11 => ((bool)connection) ? new Int64Value(1L, (PrimitiveType)7) : new Int64Value(0L, (PrimitiveType)7),
					(TypeCategory)7 => new Int64Value((long)connection, (PrimitiveType)7),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)8:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int64Value((ulong)(char)connection, (PrimitiveType)8),
					(TypeCategory)11 => (bool)connection ? new Int64Value(1uL, (PrimitiveType)8) : new Int64Value(0uL, (PrimitiveType)8),
					(TypeCategory)8 => new Int64Value((ulong)connection, (PrimitiveType)8),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)9:
				if (typeCategory2 == (TypeCategory)9)
				{
					stackValue = new FloatingPointValue((float)connection);
					goto default;
				}
				throw new InvalidCastException();
			case (TypeCategory)10:
				if (typeCategory2 == (TypeCategory)10)
				{
					stackValue = new FloatingPointValue((double)connection);
					goto default;
				}
				throw new InvalidCastException();
			case (TypeCategory)11:
				switch (typeCategory2)
				{
				case (TypeCategory)1:
					stackValue = new Int32Value((sbyte)connection != 0);
					break;
				case (TypeCategory)2:
					stackValue = new Int32Value((byte)connection != 0);
					break;
				case (TypeCategory)3:
					stackValue = new Int32Value((short)connection != 0);
					break;
				case (TypeCategory)4:
					stackValue = new Int32Value((ushort)connection != 0);
					break;
				case (TypeCategory)5:
					stackValue = new Int32Value((int)connection != 0);
					break;
				case (TypeCategory)6:
					stackValue = new Int32Value((uint)connection != 0);
					break;
				case (TypeCategory)7:
					stackValue = new Int32Value((ulong)(long)connection > 0uL);
					break;
				case (TypeCategory)8:
					stackValue = new Int32Value((ulong)connection > 0L);
					break;
				case (TypeCategory)11:
					stackValue = new Int32Value((bool)connection);
					break;
				case (TypeCategory)9:
				case (TypeCategory)10:
				case (TypeCategory)12:
				case (TypeCategory)13:
				case (TypeCategory)14:
				case (TypeCategory)15:
				case (TypeCategory)16:
					throw new InvalidCastException();
				default:
					stackValue = new Int32Value(connection != null);
					break;
				case (TypeCategory)18:
					stackValue = new Int32Value(acceptconfig: false);
					break;
				}
				goto default;
			case (TypeCategory)12:
				if (typeCategory2 == (TypeCategory)12)
				{
					stackValue = new NativeIntValue((IntPtr)connection);
					goto default;
				}
				throw new InvalidCastException();
			case (TypeCategory)13:
				if (typeCategory2 == (TypeCategory)13)
				{
					stackValue = new NativeIntValue((UIntPtr)connection);
					goto default;
				}
				throw new InvalidCastException();
			case (TypeCategory)14:
				stackValue = new StringValue(connection as string);
				goto default;
			case (TypeCategory)15:
				stackValue = typeCategory2 switch
				{
					(TypeCategory)15 => new Int32Value((char)connection, (PrimitiveType)15),
					(TypeCategory)1 => new Int32Value((sbyte)connection, (PrimitiveType)15),
					(TypeCategory)2 => new Int32Value((byte)connection, (PrimitiveType)15),
					(TypeCategory)3 => new Int32Value((short)connection, (PrimitiveType)15),
					(TypeCategory)4 => new Int32Value((ushort)connection, (PrimitiveType)15),
					(TypeCategory)5 => new Int32Value((int)connection, (PrimitiveType)15),
					(TypeCategory)6 => new Int32Value((int)(uint)connection, (PrimitiveType)15),
					_ => throw new InvalidCastException(),
				};
				goto default;
			case (TypeCategory)16:
			case (TypeCategory)17:
				stackValue = FromObject(connection);
				goto default;
			default:
				if (key.IsByRef)
				{
					stackValue = new ValueReference(stackValue, key.GetElementType());
				}
				return stackValue;
			case (TypeCategory)18:
				throw new InvalidCastException();
			}
		}

		private static StackValue FromObject(object instance)
		{
			if (instance != null && instance.GetType().IsEnum)
			{
				Type underlyingType = Enum.GetUnderlyingType(instance.GetType());
				object connection = Convert.ChangeType(instance, underlyingType);
				StackValue stackValue = AsNumericValue(CreateForType(underlyingType, connection));
				if (stackValue != null)
				{
					return stackValue as NumericValue;
				}
			}
			return new ObjectValue(instance);
		}

		private static NumericValue AsNumericValue(StackValue value)
		{
			NumericValue numericValue = value as NumericValue;
			if (numericValue == null && value.IsManagedReference())
			{
				numericValue = value.Dereference() as NumericValue;
			}
			return numericValue;
		}
	}

	private class ObjectValue : StackValue
	{
		public object value;

		public Type valueType;

		public ObjectValue()
			: this(null)
		{
		}

		internal override void Assign(StackValue def)
		{
			if (!(def is ObjectValue))
			{
				value = def.Dereference();
				return;
			}
			value = ((ObjectValue)def).value;
			valueType = ((ObjectValue)def).valueType;
		}

		internal override void StoreIndirect(StackValue reference)
		{
			Assign(reference);
		}

		public ObjectValue(object i)
			: base((StackValueKind)0)
		{
			value = i;
			valueType = null;
		}

		public ObjectValue(object param, Type reg)
			: base((StackValueKind)0)
		{
			value = param;
			valueType = reg;
		}

		public override string ToString()
		{
			if (value != null)
			{
				return value.ToString();
			}
			return ((VMMessage)5/*cast due to .constrained prefix*/).ToString();
		}

		internal override object ToObject(Type key)
		{
			if (value == null)
			{
				return null;
			}
			if (key != null && key.IsByRef)
			{
				key = key.GetElementType();
			}
			if (value is StackValue)
			{
				if (!(valueType != null))
				{
					object obj = ((StackValue)value).ToObject(key);
					if (obj != null && key != null && obj.GetType() != key)
					{
						if (!(key == typeof(RuntimeFieldHandle)) || !(obj is FieldInfo))
						{
							if (key == typeof(RuntimeTypeHandle) && obj is Type)
							{
								obj = ((Type)obj).TypeHandle;
							}
							else if (key == typeof(RuntimeMethodHandle) && obj is MethodBase)
							{
								obj = ((MethodBase)obj).MethodHandle;
							}
						}
						else
						{
							obj = ((FieldInfo)obj).FieldHandle;
						}
					}
					return obj;
				}
				return ((StackValue)value).ToObject(valueType);
			}
			object obj2 = value;
			if (obj2 != null && key != null && obj2.GetType() != key)
			{
				if (key == typeof(RuntimeFieldHandle) && obj2 is FieldInfo)
				{
					obj2 = ((FieldInfo)obj2).FieldHandle;
				}
				else if (key == typeof(RuntimeTypeHandle) && obj2 is Type)
				{
					obj2 = ((Type)obj2).TypeHandle;
				}
				else if (key == typeof(RuntimeMethodHandle) && obj2 is MethodBase)
				{
					obj2 = ((MethodBase)obj2).MethodHandle;
				}
			}
			return obj2;
		}

		internal override bool EqualTo(StackValue key)
		{
			if (key.IsManagedReference())
			{
				return ((ManagedReference)key).EqualTo(this);
			}
			object obj = ToObject(null);
			object obj2 = key.ToObject(null);
			return obj == obj2;
		}

		internal override bool NotEqualTo(StackValue ident)
		{
			if (!ident.IsManagedReference())
			{
				object obj = ToObject(null);
				object obj2 = ident.ToObject(null);
				return obj != obj2;
			}
			return ((ManagedReference)ident).NotEqualTo(this);
		}

		internal override StackValue Dereference()
		{
			if (!(value is StackValue stackValue))
			{
				return this;
			}
			return stackValue.Dereference();
		}

		internal override bool IsTrue()
		{
			if (value == null)
			{
				return false;
			}
			if (!(value is StackValue stackValue))
			{
				return true;
			}
			if (stackValue.ToObject(null) != null)
			{
				return true;
			}
			return false;
		}
	}

	private class StringValue : StackValue
	{
		public string value;

		public StringValue(string ident)
			: base((StackValueKind)6)
		{
			value = ident;
		}

		internal override void Assign(StackValue task)
		{
			value = ((StringValue)task).value;
		}

		internal override void StoreIndirect(StackValue ident)
		{
			Assign(ident);
		}

		public override string ToString()
		{
			if (value != null)
			{
				return '*' + value + '*';
			}
			return ((VMMessage)5/*cast due to .constrained prefix*/).ToString();
		}

		internal override bool IsTrue()
		{
			return value != null;
		}

		internal override object ToObject(Type ident)
		{
			return value;
		}

		internal override bool EqualTo(StackValue spec)
		{
			if (spec.IsManagedReference())
			{
				return ((ManagedReference)spec).EqualTo(this);
			}
			string text = value;
			object obj = spec.ToObject(null);
			return text == obj;
		}

		internal override bool NotEqualTo(StackValue config)
		{
			if (config.IsManagedReference())
			{
				return ((ManagedReference)config).NotEqualTo(this);
			}
			string text = value;
			object obj = config.ToObject(null);
			return text != obj;
		}

		internal override StackValue Dereference()
		{
			return this;
		}
	}

	internal class EvaluationStack
	{
		private List<StackValue> values = new List<StackValue>();

		[SpecialName]
		public int GetCount()
		{
			return values.Count;
		}

		public void Clear()
		{
			values.Clear();
		}

		public void Push(StackValue param)
		{
			values.Add(param);
		}

		public StackValue Peek()
		{
			return values[values.Count - 1];
		}

		public StackValue Pop()
		{
			StackValue result = Peek();
			if (values.Count != 0)
			{
				values.RemoveAt(values.Count - 1);
			}
			return result;
		}
	}

	internal enum VMMessage
	{

	}

	[Serializable]
	[CompilerGenerated]
	private sealed class Class6<T>
	{
		public static readonly Class6<T> _003C_003E9 = new Class6<T>();

		public static Comparison<ExceptionBlock> _003C_003E9__45_0;

		internal static object ManageIndexer;

		internal int method_0(ExceptionBlock x, ExceptionBlock y)
		{
			return x.handler.handlerStart.CompareTo(y.handler.handlerStart);
		}

		internal static bool FillIndexer()
		{
			return ManageIndexer == null;
		}
	}

	internal static VMMethodBody[] methodBodies = null;

	internal static int[] methodBodyOffsets = null;

	internal static List<string> strings;

	private static BinaryReader bytecodeReader;

	private static byte[] operandTypes;

	private static bool initialized = false;

	private static object initializationLock = 1;

	private static int dummyInstance;

	internal static object[] CreateSingleElementArray()
	{
		return new object[1];
	}

	internal static object[] ExecuteCore<T>(int var1_count, object[] pol, object res, ref T setup2)
	{
		lock (initializationLock)
		{
			if (!initialized)
			{
				initialized = true;
				LoadBytecodeResource();
			}
		}
		VMMethodBody vMMethodBody = null;
		if (methodBodies[var1_count] != null)
		{
			vMMethodBody = methodBodies[var1_count];
		}
		else
		{
			bytecodeReader.BaseStream.Position = methodBodyOffsets[var1_count];
			vMMethodBody = new VMMethodBody();
			Module module = typeof(ReactorVirtualMachine).Module;
			int metadataToken = ReadCompressedInt32(bytecodeReader);
			int num = ReadCompressedInt32(bytecodeReader);
			int num2 = ReadCompressedInt32(bytecodeReader);
			int num3 = ReadCompressedInt32(bytecodeReader);
			vMMethodBody.method = module.ResolveMethod(metadataToken);
			ParameterInfo[] parameters = vMMethodBody.method.GetParameters();
			vMMethodBody.parameters = new VMParameter[parameters.Length];
			for (int i = 0; i < parameters.Length; i++)
			{
				Type type = parameters[i].ParameterType;
				VMParameter vMParameter = new VMParameter();
				vMParameter.isByRef = type.IsByRef;
				vMParameter.index = i;
				vMMethodBody.parameters[i] = vMParameter;
				if (type.IsByRef)
				{
					type = type.GetElementType();
				}
				PrimitiveType primitiveType = (PrimitiveType)0;
				primitiveType = ((type == typeof(string)) ? ((PrimitiveType)14) : ((type == typeof(byte)) ? ((PrimitiveType)2) : ((type == typeof(sbyte)) ? ((PrimitiveType)1) : ((type == typeof(short)) ? ((PrimitiveType)3) : ((type == typeof(ushort)) ? ((PrimitiveType)4) : ((type == typeof(int)) ? ((PrimitiveType)5) : ((type == typeof(uint)) ? ((PrimitiveType)6) : ((type == typeof(long)) ? ((PrimitiveType)7) : ((type == typeof(ulong)) ? ((PrimitiveType)8) : ((type == typeof(float)) ? ((PrimitiveType)9) : ((type == typeof(double)) ? ((PrimitiveType)10) : ((type == typeof(bool)) ? ((PrimitiveType)11) : ((type == typeof(IntPtr)) ? ((PrimitiveType)12) : ((type == typeof(UIntPtr)) ? ((PrimitiveType)13) : ((type == typeof(char)) ? ((PrimitiveType)15) : ((PrimitiveType)0))))))))))))))));
				vMParameter.primitiveType = primitiveType;
			}
			vMMethodBody.locals = new List<VMLocal>(num);
			for (int j = 0; j < num; j++)
			{
				int num4 = ReadCompressedInt32(bytecodeReader);
				VMLocal vMLocal = new VMLocal();
				vMLocal.advisorGetter = null;
				if (num4 >= 0 && num4 < 50)
				{
					vMLocal.primitiveType = (PrimitiveType)(num4 & 0x1F);
					vMLocal.keepsReference = (num4 & 0x20) > 0;
				}
				vMLocal.index = j;
				vMMethodBody.locals.Add(vMLocal);
			}
			vMMethodBody.exceptionBlocks = new List<ExceptionBlock>(num2);
			for (int k = 0; k < num2; k++)
			{
				int tryStart = ReadCompressedInt32(bytecodeReader);
				int tryEnd = ReadCompressedInt32(bytecodeReader);
				ExceptionBlock exceptionBlock = new ExceptionBlock();
				exceptionBlock.tryStart = tryStart;
				exceptionBlock.tryEnd = tryEnd;
				ExceptionHandler exceptionHandler = (exceptionBlock.handler = new ExceptionHandler());
				tryStart = ReadCompressedInt32(bytecodeReader);
				tryEnd = ReadCompressedInt32(bytecodeReader);
				int num5 = ReadCompressedInt32(bytecodeReader);
				exceptionHandler.handlerStart = tryStart;
				exceptionHandler.handlerEnd = tryEnd;
				exceptionHandler.handlerKind = num5;
				switch (num5)
				{
				case 0:
					exceptionHandler.catchType = module.ResolveType(ReadCompressedInt32(bytecodeReader));
					break;
				case 1:
					exceptionHandler.filterStart = ReadCompressedInt32(bytecodeReader);
					break;
				default:
					ReadCompressedInt32(bytecodeReader);
					break;
				}
				vMMethodBody.exceptionBlocks.Add(exceptionBlock);
			}
			vMMethodBody.exceptionBlocks.Sort((ExceptionBlock x, ExceptionBlock y) => x.handler.handlerStart.CompareTo(y.handler.handlerStart));
			vMMethodBody.instructions = new List<VMInstruction>(num3);
			for (int num6 = 0; num6 < num3; num6++)
			{
				VMInstruction vMInstruction = new VMInstruction();
				byte b = (byte)(vMInstruction.opCode = (VMOpCode)bytecodeReader.ReadByte());
				if (b < 176)
				{
					int num7 = operandTypes[b];
					if (num7 == 0)
					{
						vMInstruction.operand = null;
					}
					else
					{
						object obj = null;
						switch (num7)
						{
						case 1:
							obj = ReadCompressedInt32(bytecodeReader);
							goto IL_0564;
						case 2:
							obj = bytecodeReader.ReadInt64();
							goto IL_0564;
						case 3:
							obj = bytecodeReader.ReadSingle();
							goto IL_0564;
						case 4:
							obj = bytecodeReader.ReadDouble();
							goto IL_0564;
						case 5:
						{
							int num8 = ReadCompressedInt32(bytecodeReader);
							int[] array = new int[num8];
							for (int num9 = 0; num9 < num8; num9++)
							{
								array[num9] = ReadCompressedInt32(bytecodeReader);
							}
							obj = array;
							goto IL_0564;
						}
						default:
							{
								throw new Exception();
							}
							IL_0564:
							vMInstruction.operand = obj;
							break;
						}
					}
					vMMethodBody.instructions.Add(vMInstruction);
					continue;
				}
				throw new Exception();
			}
			methodBodies[var1_count] = vMMethodBody;
		}
		MethodInterpreter methodInterpreter = new MethodInterpreter();
		methodInterpreter.methodBody = vMMethodBody;
		ParameterInfo[] parameters2 = vMMethodBody.method.GetParameters();
		bool flag = false;
		int num10 = 0;
		if (vMMethodBody.method is MethodInfo && ((MethodInfo)vMMethodBody.method).ReturnType != typeof(void))
		{
			flag = true;
		}
		if (vMMethodBody.method.IsStatic)
		{
			methodInterpreter.arguments = new StackValue[parameters2.Length];
			for (int num11 = 0; num11 < parameters2.Length; num11++)
			{
				Type parameterType = parameters2[num11].ParameterType;
				methodInterpreter.arguments[num11] = StackValue.CreateForType(parameterType, pol[num11]);
				if (parameterType.IsByRef)
				{
					num10++;
				}
			}
		}
		else
		{
			methodInterpreter.arguments = new StackValue[parameters2.Length + 1];
			if (vMMethodBody.method.DeclaringType.IsValueType)
			{
				methodInterpreter.arguments[0] = new ValueReference(new ObjectValue(res), vMMethodBody.method.DeclaringType);
			}
			else
			{
				methodInterpreter.arguments[0] = new ObjectValue(res);
			}
			for (int num12 = 0; num12 < parameters2.Length; num12++)
			{
				Type parameterType2 = parameters2[num12].ParameterType;
				if (parameterType2.IsByRef)
				{
					methodInterpreter.arguments[num12 + 1] = StackValue.CreateForType(parameterType2, pol[num12]);
					num10++;
				}
				else
				{
					methodInterpreter.arguments[num12 + 1] = StackValue.CreateForType(parameterType2, pol[num12]);
				}
			}
		}
		methodInterpreter.locals = new StackValue[vMMethodBody.locals.Count];
		for (int num13 = 0; num13 < vMMethodBody.locals.Count; num13++)
		{
			VMLocal vMLocal2 = vMMethodBody.locals[num13];
			switch (vMLocal2.primitiveType)
			{
			case (PrimitiveType)0:
				methodInterpreter.locals[num13] = null;
				break;
			case (PrimitiveType)7:
			case (PrimitiveType)8:
				methodInterpreter.locals[num13] = new Int64Value(0L, vMLocal2.primitiveType);
				break;
			case (PrimitiveType)9:
			case (PrimitiveType)10:
				methodInterpreter.locals[num13] = new FloatingPointValue(0.0, vMLocal2.primitiveType);
				break;
			case (PrimitiveType)12:
				methodInterpreter.locals[num13] = new NativeIntValue(IntPtr.Zero);
				break;
			case (PrimitiveType)13:
				methodInterpreter.locals[num13] = new NativeIntValue(UIntPtr.Zero);
				break;
			case (PrimitiveType)14:
				methodInterpreter.locals[num13] = null;
				break;
			case (PrimitiveType)1:
			case (PrimitiveType)2:
			case (PrimitiveType)3:
			case (PrimitiveType)4:
			case (PrimitiveType)5:
			case (PrimitiveType)6:
			case (PrimitiveType)11:
			case (PrimitiveType)15:
				methodInterpreter.locals[num13] = new Int32Value(0, vMLocal2.primitiveType);
				break;
			case (PrimitiveType)16:
				methodInterpreter.locals[num13] = new ObjectValue(null);
				break;
			}
		}
		try
		{
			methodInterpreter.Run();
		}
		finally
		{
			methodInterpreter.Cleanup();
		}
		int num14 = 0;
		if (flag)
		{
			num14 = 1;
		}
		num14 += num10;
		object[] array2 = new object[num14];
		if (flag)
		{
			array2[0] = null;
		}
		if (vMMethodBody.method is MethodInfo)
		{
			MethodInfo methodInfo = (MethodInfo)vMMethodBody.method;
			if (methodInfo.ReturnType != typeof(void) && methodInterpreter.returnValue != null)
			{
				array2[0] = methodInterpreter.returnValue.ToObject(methodInfo.ReturnType);
			}
		}
		if (num10 > 0)
		{
			int num15 = 0;
			if (flag)
			{
				num15++;
			}
			for (int num16 = 0; num16 < parameters2.Length; num16++)
			{
				Type parameterType3 = parameters2[num16].ParameterType;
				if (!parameterType3.IsByRef)
				{
					continue;
				}
				parameterType3 = parameterType3.GetElementType();
				if (methodInterpreter.arguments[num16] != null)
				{
					if (vMMethodBody.method.IsStatic)
					{
						array2[num15] = methodInterpreter.arguments[num16].ToObject(parameterType3);
					}
					else
					{
						array2[num15] = methodInterpreter.arguments[num16 + 1].ToObject(parameterType3);
					}
				}
				else
				{
					array2[num15] = null;
				}
				num15++;
			}
		}
		if (!vMMethodBody.method.IsStatic && vMMethodBody.method.DeclaringType.IsValueType)
		{
			setup2 = (T)methodInterpreter.arguments[0].ToObject(vMMethodBody.method.DeclaringType);
		}
		return array2;
	}

	internal static object[] Execute(int min_asset, object[] visitor, object filter)
	{
		return ExecuteCore(min_asset, visitor, filter, ref dummyInstance);
	}

	internal static object[] ExecuteWithInstance<T>(int asset, object[] map, ref T control)
	{
		return ExecuteCore(asset, map, control, ref control);
	}

	internal static void LoadBytecodeResource()
	{
		if (methodBodyOffsets == null)
		{
			BinaryReader binaryReader = new BinaryReader(typeof(ReactorVirtualMachine).Assembly.GetManifestResourceStream("Service.Resolver"));
			binaryReader.BaseStream.Position = 0L;
			byte[] config = binaryReader.ReadBytes((int)binaryReader.BaseStream.Length);
			binaryReader.Close();
			ParseBytecode(config);
		}
	}

	internal static void ParseBytecode(byte[] config)
	{
		bytecodeReader = new BinaryReader(new MemoryStream(config));
		operandTypes = new byte[255];
		int num = ReadCompressedInt32(bytecodeReader);
		for (int i = 0; i < num; i++)
		{
			int num2 = bytecodeReader.ReadByte();
			operandTypes[num2] = bytecodeReader.ReadByte();
		}
		num = ReadCompressedInt32(bytecodeReader);
		strings = new List<string>(num);
		for (int j = 0; j < num; j++)
		{
			strings.Add(Encoding.Unicode.GetString(bytecodeReader.ReadBytes(ReadCompressedInt32(bytecodeReader))));
		}
		num = ReadCompressedInt32(bytecodeReader);
		methodBodies = new VMMethodBody[num];
		methodBodyOffsets = new int[num];
		for (int k = 0; k < num; k++)
		{
			methodBodies[k] = null;
			methodBodyOffsets[k] = ReadCompressedInt32(bytecodeReader);
		}
		int num3 = (int)bytecodeReader.BaseStream.Position;
		for (int l = 0; l < num; l++)
		{
			int num4 = methodBodyOffsets[l];
			methodBodyOffsets[l] = num3;
			num3 += num4;
		}
	}

	internal static int ReadCompressedInt32(BinaryReader init)
	{
		bool flag = false;
		uint num = 0u;
		uint num2 = init.ReadByte();
		num = 0 | (num2 & 0x3F);
		if ((num2 & 0x40) != 0)
		{
			flag = true;
		}
		if (num2 >= 128)
		{
			int num3 = 0;
			while (true)
			{
				uint num4 = init.ReadByte();
				num |= (num4 & 0x7F) << 7 * num3 + 6;
				if (num4 < 128)
				{
					break;
				}
				num3++;
			}
			if (flag)
			{
				return (int)(~num);
			}
			return (int)num;
		}
		if (!flag)
		{
			return (int)num;
		}
		return (int)(~num);
	}
}
