using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

internal class ReactorRuntime
{
	private delegate void ExpressionResolverImporter(object o);

	internal class ItemGetter : Attribute
	{
		internal class FactoryGetter<T>
		{
			private static object PrepareStatus;

			internal static bool SetStatus()
			{
				return PrepareStatus == null;
			}
		}

		public ItemGetter(object last)
		{
		}
	}

	internal class StringEncryptor
	{
		internal static string EncryptString(string instance, string cust)
		{
			byte[] bytes = Encoding.Unicode.GetBytes(instance);
			byte[] key = new byte[32]
			{
				82, 102, 104, 110, 32, 77, 24, 34, 118, 181,
				51, 17, 18, 51, 12, 109, 10, 32, 77, 24,
				34, 158, 161, 41, 97, 28, 118, 181, 5, 25,
				1, 88
			};
			byte[] iV = ComputeMd5(Encoding.Unicode.GetBytes(cust));
			MemoryStream memoryStream = new MemoryStream();
			SymmetricAlgorithm symmetricAlgorithm = CreateAesAlgorithm();
			symmetricAlgorithm.Key = key;
			symmetricAlgorithm.IV = iV;
			CryptoStream cryptoStream = new CryptoStream(memoryStream, symmetricAlgorithm.CreateEncryptor(), CryptoStreamMode.Write);
			cryptoStream.Write(bytes, 0, bytes.Length);
			cryptoStream.Close();
			return Convert.ToBase64String(memoryStream.ToArray());
		}
	}

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	internal delegate uint CompileMethodDelegate(IntPtr classthis, IntPtr comp, IntPtr info, [MarshalAs(UnmanagedType.U4)] uint flags, IntPtr nativeEntry, ref uint nativeSizeOfCode);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate IntPtr ValPolicyList();

	internal struct TemplateGetter
	{
		internal bool m_BaseGetter;

		internal byte[] decoratorGetter;
	}

	internal class BinaryReaderWrapper
	{
		private BinaryReader reader;

		public BinaryReaderWrapper(Stream reference)
		{
			reader = new BinaryReader(reference);
		}

		[SpecialName]
		internal Stream GetBaseStream()
		{
			return reader.BaseStream;
		}

		internal byte[] ReadBytes(int identmax)
		{
			return reader.ReadBytes(identmax);
		}

		internal int Read(byte[] info, int result_offset, int temp_high)
		{
			return reader.Read(info, result_offset, temp_high);
		}

		internal int ReadInt32()
		{
			return reader.ReadInt32();
		}

		internal void Close()
		{
			reader.Close();
		}
	}

	[UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
	private delegate IntPtr FindResourceDelegate(IntPtr hModule, string lpName, uint lpType);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate IntPtr VirtualAllocDelegate(IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int WriteProcessMemoryDelegate(IntPtr hProcess, IntPtr lpBaseAddress, [In][Out] byte[] buffer, uint size, out IntPtr lpNumberOfBytesWritten);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int VirtualProtectDelegate(IntPtr lpAddress, int dwSize, int flNewProtect, ref int lpflOldProtect);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate IntPtr OpenProcessDelegate(uint dwDesiredAccess, int bInheritHandle, uint dwProcessId);

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int CloseHandleDelegate(IntPtr ptr);

	[Flags]
	private enum Enum0
	{

	}

	internal static Assembly runtimeAssembly;

	private static uint[] md5SineTable;

	private static bool fipsPolicyChecked;

	private static object stringTableLock;

	private static string[] _Proc;

	private static int m_GetterGetter;

	private static int _DispatcherGetter;

	internal static CompileMethodDelegate _ConfigurationGetter;

	private static long m_SpecificationGetter;

	private static bool _ComposerGetter;

	private static bool _IdentifierGetter;

	private static IntPtr m_ResolverGetter;

	private static FindResourceDelegate findResource;

	private static IntPtr kernel32Handle;

	private static string hashedStringPrefix;

	private static bool fipsAlgorithmsRequired;

	private static bool helper;

	private static IntPtr m_Rules;

	private static List<int> decryptedStringOffsets;

	private static long methodGetter;

	private static int attributeGetter;

	private static SortedList m_ParameterGetter;

	[ItemGetter(typeof(ItemGetter.FactoryGetter<object>[]))]
	private static bool _PolicyGetter;

	private static IntPtr m_Producer;

	private static int callerCheckCount;

	private static VirtualProtectDelegate virtualProtect;

	internal static RSACryptoServiceProvider strongNameRsa;

	private static byte[] stringTable;

	private static byte[] m_Manager;

	private static int _ContextGetter;

	private static bool _ReponseGetter;

	private static WriteProcessMemoryDelegate writeProcessMemory;

	private static VirtualAllocDelegate virtualAlloc;

	private static Dictionary<int, int> proxyTokenMap;

	internal static Hashtable m_IndexerGetter;

	private static List<string> decryptedStrings;

	private static CloseHandleDelegate closeHandle;

	private static OpenProcessDelegate openProcess;

	private static object proxyTokenMapLock;

	internal static CompileMethodDelegate collectionGetter;

	private static int[] m_InitializerGetter;

	static ReactorRuntime()
	{
		helper = false;
		runtimeAssembly = typeof(ReactorRuntime).Assembly;
		md5SineTable = new uint[64]
		{
			3614090360u, 3905402710u, 606105819u, 3250441966u, 4118548399u, 1200080426u, 2821735955u, 4249261313u, 1770035416u, 2336552879u,
			4294925233u, 2304563134u, 1804603682u, 4254626195u, 2792965006u, 1236535329u, 4129170786u, 3225465664u, 643717713u, 3921069994u,
			3593408605u, 38016083u, 3634488961u, 3889429448u, 568446438u, 3275163606u, 4107603335u, 1163531501u, 2850285829u, 4243563512u,
			1735328473u, 2368359562u, 4294588738u, 2272392833u, 1839030562u, 4259657740u, 2763975236u, 1272893353u, 4139469664u, 3200236656u,
			681279174u, 3936430074u, 3572445317u, 76029189u, 3654602809u, 3873151461u, 530742520u, 3299628645u, 4096336452u, 1126891415u,
			2878612391u, 4237533241u, 1700485571u, 2399980690u, 4293915773u, 2240044497u, 1873313359u, 4264355552u, 2734768916u, 1309151649u,
			4149444226u, 3174756917u, 718787259u, 3951481745u
		};
		fipsPolicyChecked = false;
		fipsAlgorithmsRequired = false;
		strongNameRsa = null;
		proxyTokenMap = null;
		proxyTokenMapLock = new object();
		callerCheckCount = 0;
		stringTableLock = new object();
		decryptedStrings = null;
		decryptedStringOffsets = null;
		stringTable = new byte[0];
		m_Manager = new byte[0];
		m_Rules = IntPtr.Zero;
		m_Producer = IntPtr.Zero;
		_Proc = new string[0];
		m_InitializerGetter = new int[0];
		m_GetterGetter = 1;
		_ReponseGetter = false;
		m_ParameterGetter = new SortedList();
		_DispatcherGetter = 0;
		methodGetter = 0L;
		_ConfigurationGetter = null;
		collectionGetter = null;
		m_SpecificationGetter = 0L;
		_ContextGetter = 0;
		_ComposerGetter = false;
		_IdentifierGetter = false;
		attributeGetter = 0;
		m_ResolverGetter = IntPtr.Zero;
		_PolicyGetter = false;
		m_IndexerGetter = new Hashtable();
		findResource = null;
		virtualAlloc = null;
		writeProcessMemory = null;
		virtualProtect = null;
		openProcess = null;
		closeHandle = null;
		kernel32Handle = IntPtr.Zero;
		hashedStringPrefix = Encoding.Unicode.GetString(new byte[8] { 134, 123, 241, 8, 24, 98, 77, 199 });
		try
		{
			RSACryptoServiceProvider.UseMachineKeyStore = true;
		}
		catch
		{
		}
	}

	private void NewHelper()
	{
	}

	internal static byte[] ComputeMd5Managed(byte[] value)
	{
		uint[] array = new uint[16];
		uint num = (uint)((448 - value.Length * 8 % 512 + 512) % 512);
		if (num == 0)
		{
			num = 512u;
		}
		uint num2 = (uint)(value.Length + num / 8 + 8L);
		ulong num3 = (ulong)(value.Length * 8L);
		byte[] array2 = new byte[num2];
		for (int i = 0; i < value.Length; i++)
		{
			array2[i] = value[i];
		}
		array2[value.Length] |= 128;
		for (int num4 = 8; num4 > 0; num4--)
		{
			array2[num2 - num4] = (byte)((num3 >> (8 - num4) * 8) & 0xFFL);
		}
		uint num5 = (uint)(array2.Length * 8) / 32u;
		uint reference = 1732584193u;
		uint reference2 = 4023233417u;
		uint reference3 = 2562383102u;
		uint reference4 = 271733878u;
		for (uint num6 = 0u; num6 < num5 / 16; num6++)
		{
			uint num7 = num6 << 6;
			for (uint num8 = 0u; num8 < 61; num8 += 4)
			{
				array[num8 >> 2] = (uint)((array2[num7 + (num8 + 3)] << 24) | (array2[num7 + (num8 + 2)] << 16) | (array2[num7 + (num8 + 1)] << 8) | array2[num7 + num8]);
			}
			uint num9 = reference;
			uint num10 = reference2;
			uint num11 = reference3;
			uint num12 = reference4;
			Md5RoundF(ref reference, reference2, reference3, reference4, 0u, 7, 1u, array);
			Md5RoundF(ref reference4, reference, reference2, reference3, 1u, 12, 2u, array);
			Md5RoundF(ref reference3, reference4, reference, reference2, 2u, 17, 3u, array);
			Md5RoundF(ref reference2, reference3, reference4, reference, 3u, 22, 4u, array);
			Md5RoundF(ref reference, reference2, reference3, reference4, 4u, 7, 5u, array);
			Md5RoundF(ref reference4, reference, reference2, reference3, 5u, 12, 6u, array);
			Md5RoundF(ref reference3, reference4, reference, reference2, 6u, 17, 7u, array);
			Md5RoundF(ref reference2, reference3, reference4, reference, 7u, 22, 8u, array);
			Md5RoundF(ref reference, reference2, reference3, reference4, 8u, 7, 9u, array);
			Md5RoundF(ref reference4, reference, reference2, reference3, 9u, 12, 10u, array);
			Md5RoundF(ref reference3, reference4, reference, reference2, 10u, 17, 11u, array);
			Md5RoundF(ref reference2, reference3, reference4, reference, 11u, 22, 12u, array);
			Md5RoundF(ref reference, reference2, reference3, reference4, 12u, 7, 13u, array);
			Md5RoundF(ref reference4, reference, reference2, reference3, 13u, 12, 14u, array);
			Md5RoundF(ref reference3, reference4, reference, reference2, 14u, 17, 15u, array);
			Md5RoundF(ref reference2, reference3, reference4, reference, 15u, 22, 16u, array);
			Md5RoundG(ref reference, reference2, reference3, reference4, 1u, 5, 17u, array);
			Md5RoundG(ref reference4, reference, reference2, reference3, 6u, 9, 18u, array);
			Md5RoundG(ref reference3, reference4, reference, reference2, 11u, 14, 19u, array);
			Md5RoundG(ref reference2, reference3, reference4, reference, 0u, 20, 20u, array);
			Md5RoundG(ref reference, reference2, reference3, reference4, 5u, 5, 21u, array);
			Md5RoundG(ref reference4, reference, reference2, reference3, 10u, 9, 22u, array);
			Md5RoundG(ref reference3, reference4, reference, reference2, 15u, 14, 23u, array);
			Md5RoundG(ref reference2, reference3, reference4, reference, 4u, 20, 24u, array);
			Md5RoundG(ref reference, reference2, reference3, reference4, 9u, 5, 25u, array);
			Md5RoundG(ref reference4, reference, reference2, reference3, 14u, 9, 26u, array);
			Md5RoundG(ref reference3, reference4, reference, reference2, 3u, 14, 27u, array);
			Md5RoundG(ref reference2, reference3, reference4, reference, 8u, 20, 28u, array);
			Md5RoundG(ref reference, reference2, reference3, reference4, 13u, 5, 29u, array);
			Md5RoundG(ref reference4, reference, reference2, reference3, 2u, 9, 30u, array);
			Md5RoundG(ref reference3, reference4, reference, reference2, 7u, 14, 31u, array);
			Md5RoundG(ref reference2, reference3, reference4, reference, 12u, 20, 32u, array);
			Md5RoundH(ref reference, reference2, reference3, reference4, 5u, 4, 33u, array);
			Md5RoundH(ref reference4, reference, reference2, reference3, 8u, 11, 34u, array);
			Md5RoundH(ref reference3, reference4, reference, reference2, 11u, 16, 35u, array);
			Md5RoundH(ref reference2, reference3, reference4, reference, 14u, 23, 36u, array);
			Md5RoundH(ref reference, reference2, reference3, reference4, 1u, 4, 37u, array);
			Md5RoundH(ref reference4, reference, reference2, reference3, 4u, 11, 38u, array);
			Md5RoundH(ref reference3, reference4, reference, reference2, 7u, 16, 39u, array);
			Md5RoundH(ref reference2, reference3, reference4, reference, 10u, 23, 40u, array);
			Md5RoundH(ref reference, reference2, reference3, reference4, 13u, 4, 41u, array);
			Md5RoundH(ref reference4, reference, reference2, reference3, 0u, 11, 42u, array);
			Md5RoundH(ref reference3, reference4, reference, reference2, 3u, 16, 43u, array);
			Md5RoundH(ref reference2, reference3, reference4, reference, 6u, 23, 44u, array);
			Md5RoundH(ref reference, reference2, reference3, reference4, 9u, 4, 45u, array);
			Md5RoundH(ref reference4, reference, reference2, reference3, 12u, 11, 46u, array);
			Md5RoundH(ref reference3, reference4, reference, reference2, 15u, 16, 47u, array);
			Md5RoundH(ref reference2, reference3, reference4, reference, 2u, 23, 48u, array);
			Md5RoundI(ref reference, reference2, reference3, reference4, 0u, 6, 49u, array);
			Md5RoundI(ref reference4, reference, reference2, reference3, 7u, 10, 50u, array);
			Md5RoundI(ref reference3, reference4, reference, reference2, 14u, 15, 51u, array);
			Md5RoundI(ref reference2, reference3, reference4, reference, 5u, 21, 52u, array);
			Md5RoundI(ref reference, reference2, reference3, reference4, 12u, 6, 53u, array);
			Md5RoundI(ref reference4, reference, reference2, reference3, 3u, 10, 54u, array);
			Md5RoundI(ref reference3, reference4, reference, reference2, 10u, 15, 55u, array);
			Md5RoundI(ref reference2, reference3, reference4, reference, 1u, 21, 56u, array);
			Md5RoundI(ref reference, reference2, reference3, reference4, 8u, 6, 57u, array);
			Md5RoundI(ref reference4, reference, reference2, reference3, 15u, 10, 58u, array);
			Md5RoundI(ref reference3, reference4, reference, reference2, 6u, 15, 59u, array);
			Md5RoundI(ref reference2, reference3, reference4, reference, 13u, 21, 60u, array);
			Md5RoundI(ref reference, reference2, reference3, reference4, 4u, 6, 61u, array);
			Md5RoundI(ref reference4, reference, reference2, reference3, 11u, 10, 62u, array);
			Md5RoundI(ref reference3, reference4, reference, reference2, 2u, 15, 63u, array);
			Md5RoundI(ref reference2, reference3, reference4, reference, 9u, 21, 64u, array);
			reference += num9;
			reference2 += num10;
			reference3 += num11;
			reference4 += num12;
		}
		byte[] array3 = new byte[16];
		Array.Copy(BitConverter.GetBytes(reference), 0, array3, 0, 4);
		Array.Copy(BitConverter.GetBytes(reference2), 0, array3, 4, 4);
		Array.Copy(BitConverter.GetBytes(reference3), 0, array3, 8, 4);
		Array.Copy(BitConverter.GetBytes(reference4), 0, array3, 12, 4);
		return array3;
	}

	private static void Md5RoundF(ref uint reference, uint visitor_count, uint offset_temp, uint spec2_Z, uint token3_Y, ushort setup4X, uint row_reference5, uint[] task6)
	{
		reference = visitor_count + RotateLeft(reference + ((visitor_count & offset_temp) | (~visitor_count & spec2_Z)) + task6[token3_Y] + md5SineTable[row_reference5 - 1], setup4X);
	}

	private static void Md5RoundG(ref uint res, uint selection_max, uint idx_serv, uint asset2, uint vis3_ID, ushort info4, uint indexivk5, uint[] visitor6)
	{
		res = selection_max + RotateLeft(res + ((selection_max & asset2) | (idx_serv & ~asset2)) + visitor6[vis3_ID] + md5SineTable[indexivk5 - 1], info4);
	}

	private static void Md5RoundH(ref uint first, uint insertPREDAt, uint pool_amount, uint uint_0, uint ID_init3, ushort max_cont4, uint sum_def5, uint[] token6)
	{
		first = insertPREDAt + RotateLeft(first + (insertPREDAt ^ pool_amount ^ uint_0) + token6[ID_init3] + md5SineTable[sum_def5 - 1], max_cont4);
	}

	private static void Md5RoundI(ref uint var1, uint indexOf_token, uint proc_Low, uint size_setup2, uint column_reg3, ushort task4_end, uint minres5, uint[] last6)
	{
		var1 = indexOf_token + RotateLeft(var1 + (proc_Low ^ (indexOf_token | ~size_setup2)) + last6[column_reg3] + md5SineTable[minres5 - 1], task4_end);
	}

	private static uint RotateLeft(uint uint_0, ushort no__vis)
	{
		return (uint_0 >> 32 - no__vis) | (uint_0 << (int)no__vis);
	}

	internal static bool RequiresFipsAlgorithms()
	{
		if (!fipsPolicyChecked)
		{
			DetectFipsPolicy();
			fipsPolicyChecked = true;
		}
		return fipsAlgorithmsRequired;
	}

	internal ReactorRuntime()
	{
	}

	private void DecryptStringTable(byte[] init, byte[] connection, byte[] dir)
	{
		int num = dir.Length % 4;
		int num2 = dir.Length / 4;
		byte[] array = new byte[dir.Length];
		int num3 = init.Length / 4;
		uint num4 = 0u;
		uint num5 = 0u;
		uint num6 = 0u;
		if (num > 0)
		{
			num2++;
		}
		uint num7 = 0u;
		for (int i = 0; i < num2; i++)
		{
			int num8 = i % num3;
			int num9 = i * 4;
			num7 = (uint)(num8 * 4);
			num5 = (uint)((init[num7 + 3] << 24) | (init[num7 + 2] << 16) | (init[num7 + 1] << 8) | init[num7]);
			uint num10 = 255u;
			int num11 = 0;
			if (i == num2 - 1 && num > 0)
			{
				num6 = 0u;
				num4 += num5;
				for (int j = 0; j < num; j++)
				{
					if (j > 0)
					{
						num6 <<= 8;
					}
					num6 |= dir[^(1 + j)];
				}
			}
			else
			{
				num4 += num5;
				num7 = (uint)num9;
				num6 = (uint)((dir[num7 + 3] << 24) | (dir[num7 + 2] << 16) | (dir[num7 + 1] << 8) | dir[num7]);
			}
			uint num12 = num4;
			num4 = 0u;
			uint num13 = num12;
			_ = 961873700uL % 2341839105uL;
			num13 ^= num13 << 25;
			num13 += 961873700;
			num13 ^= num13 << 3;
			num13 += 1827708048;
			num13 ^= num13 >> 5;
			num13 += 814756457;
			num13 = 2052194272 + num13;
			num4 = num12 + (uint)(double)num13;
			if (i == num2 - 1 && num > 0)
			{
				uint num14 = num4 ^ num6;
				for (int k = 0; k < num; k++)
				{
					if (k > 0)
					{
						num10 <<= 8;
						num11 += 8;
					}
					array[num9 + k] = (byte)((num14 & num10) >> num11);
				}
			}
			else
			{
				uint num15 = num4 ^ num6;
				array[num9] = (byte)(num15 & 0xFF);
				array[num9 + 1] = (byte)((num15 & 0xFF00) >> 8);
				array[num9 + 2] = (byte)((num15 & 0xFF0000) >> 16);
				array[num9 + 3] = (byte)((num15 & 0xFF000000u) >> 24);
			}
		}
		stringTable = array;
	}

	internal static SymmetricAlgorithm CreateAesAlgorithm()
	{
		SymmetricAlgorithm symmetricAlgorithm = null;
		if (RequiresFipsAlgorithms())
		{
			return new AesCryptoServiceProvider();
		}
		try
		{
			return new RijndaelManaged();
		}
		catch
		{
			return (SymmetricAlgorithm)Activator.CreateInstance("System.Core, Version=3.5.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "System.Security.Cryptography.AesCryptoServiceProvider").Unwrap();
		}
	}

	internal static void DetectFipsPolicy()
	{
		try
		{
			fipsAlgorithmsRequired = CryptoConfig.AllowOnlyFipsAlgorithms;
		}
		catch
		{
		}
	}

	internal static byte[] ComputeMd5(byte[] info)
	{
		if (!RequiresFipsAlgorithms())
		{
			return new MD5CryptoServiceProvider().ComputeHash(info);
		}
		return ComputeMd5Managed(info);
	}

	internal static void HashStreamBytes(HashAlgorithm key, Stream b, uint consumer_ID, byte[] cfg2)
	{
		while (consumer_ID != 0)
		{
			int num = ((consumer_ID > (uint)cfg2.Length) ? cfg2.Length : ((int)consumer_ID));
			b.Read(cfg2, 0, num);
			HashBlock(key, cfg2, 0, num);
			consumer_ID -= (uint)num;
		}
	}

	internal static void HashBlock(HashAlgorithm v, byte[] map, int comp_Y, int result2_ID)
	{
		v.TransformBlock(map, comp_Y, result2_ID, map, comp_Y);
	}

	internal static uint RvaToFileOffset(uint indexOf_spec, int b_ID, long c, BinaryReader map2)
	{
		int num = 0;
		uint num3;
		uint num4;
		while (true)
		{
			if (num < b_ID)
			{
				map2.BaseStream.Position = c + (num * 40 + 8);
				uint num2 = map2.ReadUInt32();
				num3 = map2.ReadUInt32();
				map2.ReadUInt32();
				num4 = map2.ReadUInt32();
				if (num3 <= indexOf_spec && indexOf_spec < num3 + num2)
				{
					break;
				}
				num++;
				continue;
			}
			return 0u;
		}
		return num4 + indexOf_spec - num3;
	}

	public static void BindProxyDelegates(RuntimeTypeHandle asset)
	{
		try
		{
			Type typeFromHandle = Type.GetTypeFromHandle(asset);
			if (proxyTokenMap == null)
			{
				lock (proxyTokenMapLock)
				{
					Dictionary<int, int> dictionary = new Dictionary<int, int>();
					BinaryReader binaryReader = new BinaryReader(typeof(ReactorRuntime).Assembly.GetManifestResourceStream("Value.Tag"));
					binaryReader.BaseStream.Position = 0L;
					byte[] array = binaryReader.ReadBytes((int)binaryReader.BaseStream.Length);
					binaryReader.Close();
					if (array.Length != 0)
					{
						int num = array.Length % 4;
						int num2 = array.Length / 4;
						byte[] array2 = new byte[array.Length];
						uint num3 = 0u;
						uint num4 = 0u;
						if (num > 0)
						{
							num2++;
						}
						uint num5 = 0u;
						for (int i = 0; i < num2; i++)
						{
							int num6 = i * 4;
							uint num7 = 255u;
							int num8 = 0;
							if (i == num2 - 1 && num > 0)
							{
								num4 = 0u;
								for (int j = 0; j < num; j++)
								{
									if (j > 0)
									{
										num4 <<= 8;
									}
									num4 |= array[^(1 + j)];
								}
							}
							else
							{
								num5 = (uint)num6;
								num4 = (uint)((array[num5 + 3] << 24) | (array[num5 + 2] << 16) | (array[num5 + 1] << 8) | array[num5]);
							}
							num3 = num3;
							uint num9 = num3;
							uint num10 = num3;
							_ = 961873700uL % 2341839105uL;
							num10 ^= num10 << 25;
							num10 += 961873700;
							num10 ^= num10 << 3;
							num10 += 1827708048;
							num10 ^= num10 >> 5;
							num10 += 814756457;
							num10 = 2052194272 + num10;
							num3 = num9 + (uint)(double)num10;
							if (i == num2 - 1 && num > 0)
							{
								uint num11 = num3 ^ num4;
								for (int k = 0; k < num; k++)
								{
									if (k > 0)
									{
										num7 <<= 8;
										num8 += 8;
									}
									array2[num6 + k] = (byte)((num11 & num7) >> num8);
								}
							}
							else
							{
								uint num12 = num3 ^ num4;
								array2[num6] = (byte)(num12 & 0xFF);
								array2[num6 + 1] = (byte)((num12 & 0xFF00) >> 8);
								array2[num6 + 2] = (byte)((num12 & 0xFF0000) >> 16);
								array2[num6 + 3] = (byte)((num12 & 0xFF000000u) >> 24);
							}
						}
						array = array2;
						array2 = null;
						int num13 = array.Length / 8;
						BinaryReaderWrapper binaryReaderWrapper = new BinaryReaderWrapper(new MemoryStream(array));
						for (int l = 0; l < num13; l++)
						{
							int key = binaryReaderWrapper.ReadInt32();
							int value = binaryReaderWrapper.ReadInt32();
							dictionary.Add(key, value);
						}
						binaryReaderWrapper.Close();
					}
					proxyTokenMap = dictionary;
				}
			}
			FieldInfo[] fields = typeFromHandle.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.GetField);
			for (int m = 0; m < fields.Length; m++)
			{
				try
				{
					FieldInfo fieldInfo = fields[m];
					int metadataToken = fieldInfo.MetadataToken;
					int num14 = proxyTokenMap[metadataToken];
					bool flag = (num14 & 0x40000000) > 0;
					num14 &= 0x3FFFFFFF;
					MethodInfo methodInfo = (MethodInfo)typeof(ReactorRuntime).Module.ResolveMethod(num14, typeFromHandle.GetGenericArguments(), new Type[0]);
					if (methodInfo.IsStatic)
					{
						fieldInfo.SetValue(null, Delegate.CreateDelegate(fieldInfo.FieldType, methodInfo));
						continue;
					}
					ParameterInfo[] parameters = methodInfo.GetParameters();
					int num15 = parameters.Length + 1;
					Type[] array3 = new Type[num15];
					if (methodInfo.DeclaringType.IsValueType)
					{
						array3[0] = methodInfo.DeclaringType.MakeByRefType();
					}
					else
					{
						array3[0] = typeof(object);
					}
					for (int n = 0; n < parameters.Length; n++)
					{
						array3[n + 1] = parameters[n].ParameterType;
					}
					DynamicMethod dynamicMethod = new DynamicMethod(string.Empty, methodInfo.ReturnType, array3, typeFromHandle, skipVisibility: true);
					ILGenerator iLGenerator = dynamicMethod.GetILGenerator();
					for (int num16 = 0; num16 < num15; num16++)
					{
						switch (num16)
						{
						default:
							iLGenerator.Emit(OpCodes.Ldarg_S, num16);
							break;
						case 0:
							iLGenerator.Emit(OpCodes.Ldarg_0);
							break;
						case 1:
							iLGenerator.Emit(OpCodes.Ldarg_1);
							break;
						case 2:
							iLGenerator.Emit(OpCodes.Ldarg_2);
							break;
						case 3:
							iLGenerator.Emit(OpCodes.Ldarg_3);
							break;
						}
					}
					iLGenerator.Emit(OpCodes.Tailcall);
					iLGenerator.Emit(flag ? OpCodes.Callvirt : OpCodes.Call, methodInfo);
					iLGenerator.Emit(OpCodes.Ret);
					fieldInfo.SetValue(null, dynamicMethod.CreateDelegate(typeFromHandle));
				}
				catch
				{
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static uint MoveMethod(uint defstart)
	{
		return (uint)"{11111-22222-10009-11112}".Length;
	}

	private static void LoadStringTable(Stream task, int size_connection)
	{
		ReactorVirtualMachine.Execute(0, new object[2] { task, size_connection }, null);
	}

	internal static string DecryptString(int ident_high)
	{
		if (stringTable.Length == 0)
		{
			decryptedStrings = new List<string>();
			decryptedStringOffsets = new List<int>();
			LoadStringTable(runtimeAssembly.GetManifestResourceStream("Params.Method"), ident_high);
		}
		if (callerCheckCount < 75)
		{
			if (runtimeAssembly != new StackFrame(1).GetMethod().DeclaringType.Assembly)
			{
				throw new Exception();
			}
			callerCheckCount++;
		}
		lock (stringTableLock)
		{
			int num = BitConverter.ToInt32(stringTable, ident_high);
			if (num < decryptedStringOffsets.Count && decryptedStringOffsets[num] == ident_high)
			{
				return decryptedStrings[num];
			}
			try
			{
				byte[] array = new byte[num];
				Array.Copy(stringTable, ident_high + 4, array, 0, num);
				string text = Encoding.Unicode.GetString(array, 0, array.Length);
				decryptedStrings.Add(text);
				decryptedStringOffsets.Add(ident_high);
				Array.Copy(BitConverter.GetBytes(decryptedStrings.Count - 1), 0, stringTable, ident_high, 4);
				return text;
			}
			catch
			{
			}
		}
		return "";
	}

	internal static string DecodeBase64String(string config)
	{
		"{11111-22222-50001-00000}".Trim();
		byte[] array = Convert.FromBase64String(config);
		return Encoding.Unicode.GetString(array, 0, array.Length);
	}

	private static void EnableMachineKeyStore()
	{
		try
		{
			RSACryptoServiceProvider.UseMachineKeyStore = true;
		}
		catch
		{
		}
	}

	private static Delegate CreateNativeDelegate(IntPtr reference, Type pred)
	{
		return (Delegate)typeof(Marshal).GetMethod("GetDelegateForFunctionPointer", new Type[2]
		{
			typeof(IntPtr),
			typeof(Type)
		}).Invoke(null, new object[2] { reference, pred });
	}

	internal static object GetAssemblyPath(Assembly config)
	{
		try
		{
			if (File.Exists(config.Location))
			{
				return config.Location;
			}
		}
		catch
		{
		}
		try
		{
			if (File.Exists(config.GetName().CodeBase.ToString().Replace("file:///", "")))
			{
				return config.GetName().CodeBase.ToString().Replace("file:///", "");
			}
		}
		catch
		{
		}
		try
		{
			if (File.Exists(config.GetType().GetProperty("Location").GetValue(config, new object[0])
				.ToString()))
			{
				return config.GetType().GetProperty("Location").GetValue(config, new object[0])
					.ToString();
			}
		}
		catch
		{
		}
		return "";
	}

	[DllImport("kernel32")]
	public static extern IntPtr LoadLibrary(string def);

	[DllImport("kernel32", CharSet = CharSet.Ansi)]
	public static extern IntPtr GetProcAddress(IntPtr key, string ivk);

	private static IntPtr FindResource(IntPtr config, string visitor, uint tempHigh)
	{
		if (findResource == null)
		{
			findResource = (FindResourceDelegate)Marshal.GetDelegateForFunctionPointer(GetProcAddress(GetKernel32Handle(), "Find ".Trim() + "ResourceA"), typeof(FindResourceDelegate));
		}
		return findResource(config, visitor, tempHigh);
	}

	private static IntPtr VirtualAlloc(IntPtr v, uint indexOf_b, uint length_dir, uint min_param2)
	{
		if (virtualAlloc == null)
		{
			virtualAlloc = (VirtualAllocDelegate)Marshal.GetDelegateForFunctionPointer(GetProcAddress(GetKernel32Handle(), "Virtual ".Trim() + "Alloc"), typeof(VirtualAllocDelegate));
		}
		return virtualAlloc(v, indexOf_b, length_dir, min_param2);
	}

	private static int WriteProcessMemory(IntPtr def, IntPtr cust, [In][Out] byte[] tag, uint flagst2, out IntPtr result3)
	{
		if (writeProcessMemory == null)
		{
			writeProcessMemory = (WriteProcessMemoryDelegate)Marshal.GetDelegateForFunctionPointer(GetProcAddress(GetKernel32Handle(), "Write ".Trim() + "Process ".Trim() + "Memory"), typeof(WriteProcessMemoryDelegate));
		}
		return writeProcessMemory(def, cust, tag, flagst2, out result3);
	}

	private static int VirtualProtect(IntPtr i, int cust, int minthird, ref int visitor2)
	{
		if (virtualProtect == null)
		{
			virtualProtect = (VirtualProtectDelegate)Marshal.GetDelegateForFunctionPointer(GetProcAddress(GetKernel32Handle(), "Virtual ".Trim() + "Protect"), typeof(VirtualProtectDelegate));
		}
		return virtualProtect(i, cust, minthird, ref visitor2);
	}

	private static IntPtr OpenProcess(uint key_ID, int min_cont, uint position_filter)
	{
		if (openProcess == null)
		{
			openProcess = (OpenProcessDelegate)Marshal.GetDelegateForFunctionPointer(GetProcAddress(GetKernel32Handle(), "Open ".Trim() + "Process"), typeof(OpenProcessDelegate));
		}
		return openProcess(key_ID, min_cont, position_filter);
	}

	private static int CloseHandle(IntPtr param)
	{
		if (closeHandle == null)
		{
			closeHandle = (CloseHandleDelegate)Marshal.GetDelegateForFunctionPointer(GetProcAddress(GetKernel32Handle(), "Close ".Trim() + "Handle"), typeof(CloseHandleDelegate));
		}
		return closeHandle(param);
	}

	[SpecialName]
	private static IntPtr GetKernel32Handle()
	{
		if (kernel32Handle == IntPtr.Zero)
		{
			kernel32Handle = LoadLibrary("kernel ".Trim() + "32.dll");
		}
		return kernel32Handle;
	}

	private static byte[] ReadFileBytes(string init)
	{
		using FileStream fileStream = new FileStream(init, FileMode.Open, FileAccess.Read, FileShare.Read);
		int num = 0;
		int num2 = (int)fileStream.Length;
		byte[] array = new byte[num2];
		while (num2 > 0)
		{
			int num3 = fileStream.Read(array, num, num2);
			num += num3;
			num2 -= num3;
		}
		return array;
	}

	internal static Stream CreateMemoryStream()
	{
		return new MemoryStream();
	}

	internal static byte[] GetMemoryStreamBytes(Stream info)
	{
		return ((MemoryStream)info).ToArray();
	}

	private static byte[] DecryptWithFixedKey(byte[] item)
	{
		Stream stream = CreateMemoryStream();
		SymmetricAlgorithm symmetricAlgorithm = CreateAesAlgorithm();
		symmetricAlgorithm.Key = new byte[32]
		{
			147, 34, 58, 199, 5, 133, 179, 6, 73, 175,
			67, 171, 196, 73, 136, 136, 206, 172, 150, 50,
			74, 57, 1, 31, 133, 101, 249, 137, 202, 170,
			234, 156
		};
		symmetricAlgorithm.IV = new byte[16]
		{
			70, 67, 78, 52, 41, 235, 109, 236, 17, 65,
			116, 115, 146, 180, 40, 59
		};
		CryptoStream cryptoStream = new CryptoStream(stream, symmetricAlgorithm.CreateDecryptor(), CryptoStreamMode.Write);
		cryptoStream.Write(item, 0, item.Length);
		cryptoStream.Close();
		return GetMemoryStreamBytes(stream);
	}

	private unsafe static int GetStringHash(string setup)
	{
		fixed (char* ptr = setup)
		{
			int num = 5381;
			int num2 = 5381;
			char* ptr2 = ptr;
			int num3;
			while ((num3 = *ptr2) != 0)
			{
				num = ((num << 5) + num) ^ num3;
				num3 = ptr2[1];
				if (num3 == 0)
				{
					break;
				}
				num2 = ((num2 << 5) + num2) ^ num3;
				ptr2 += 2;
			}
			return num + num2 * 1566083941;
		}
	}

	internal static bool EqualsOrMatchesHash(string info, string caller)
	{
		if (info == caller)
		{
			return true;
		}
		if (info != null && caller != null)
		{
			bool flag = false;
			bool flag2 = false;
			int num = 0;
			int num2 = 0;
			if (info.StartsWith(hashedStringPrefix))
			{
				flag = true;
				num = (int)(info[4] | ((uint)info[5] << 8) | ((uint)info[6] << 16) | ((uint)info[7] << 24));
			}
			if (caller.StartsWith(hashedStringPrefix))
			{
				flag2 = true;
				num2 = (int)(caller[4] | ((uint)caller[5] << 8) | ((uint)caller[6] << 16) | ((uint)caller[7] << 24));
			}
			if (!flag && !flag2)
			{
				return false;
			}
			if (!flag)
			{
				num = GetStringHash(info);
			}
			if (!flag2)
			{
				num2 = GetStringHash(caller);
			}
			return num == num2;
		}
		return false;
	}

	private byte[] CustomizeMethod()
	{
		return null;
	}

	private byte[] LoginMethod()
	{
		return null;
	}

	private byte[] GetPublicKeyResourceIV()
	{
		_ = "{11111-22222-20001-00001}".Length;
		return new byte[2] { 1, 2 };
	}

	private byte[] GetPublicKeyResourceKey()
	{
		_ = "{11111-22222-20001-00002}".Length;
		return new byte[2] { 1, 2 };
	}

	private byte[] SortMethod()
	{
		_ = "{11111-22222-30001-00001}".Length;
		return new byte[2] { 1, 2 };
	}

	private byte[] ReadMethod()
	{
		_ = "{11111-22222-30001-00002}".Length;
		return new byte[2] { 1, 2 };
	}

	internal byte[] QueryMethod()
	{
		_ = "{11111-22222-40001-00001}".Length;
		return new byte[2] { 1, 2 };
	}

	internal byte[] OrderMethod()
	{
		_ = "{11111-22222-40001-00002}".Length;
		return new byte[2] { 1, 2 };
	}

	internal byte[] CreateMethod()
	{
		_ = "{11111-22222-50001-00001}".Length;
		return new byte[2] { 1, 2 };
	}

	internal byte[] InitMethod()
	{
		_ = "{11111-22222-50001-00002}".Length;
		return new byte[2] { 1, 2 };
	}

	internal static bool InsertParams()
	{
		return (object)null == null;
	}
}
