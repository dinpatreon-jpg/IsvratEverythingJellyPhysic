using System;

namespace HS2Studio.SoftBody;

internal sealed class SbContactImprint
{
	internal float CapM = 0.02f;

	internal float RoundM = 0.003f;

	internal float BlendM = 0.01f;

	internal readonly SbContactSet Caps = new SbContactSet();

	internal float Units = 1f;

	internal int[] Active = new int[0];

	internal int ActiveCount = -1;

	internal float[] ActiveDist = new float[0];

	private float[] val = new float[0];

	private int[] list = new int[0];

	private int[] mark = new int[0];

	private int listCount;

	private int stamp;

	internal float LambdaM = 0.012f;

	internal float ReachM = 0.035f;

	internal float RiseM = 0.015f;

	internal float BorderFadeM = 0.025f;

	internal float Keep = 1f;

	internal static float Hz = 7f;

	internal static float Zeta = 0.8f;

	internal int Rings = 5;

	internal int Sweeps = 10;

	internal static int RelaxPairs = 5;

	internal static float RelaxTolM = 0.003f;

	internal static bool KeepFinal = true;

	internal static bool RelaxBending = false;

	private float[] lp = new float[0];

	internal static bool ShapeV6 = true;

	internal static int OutwardPasses = 3;

	internal static float Kappa = 1.5f;

	internal static float LipCap = 0.4f;

	internal static float LipShare = 0.4f;

	internal static int V6RelaxPairs = 3;

	private float[] lip = new float[0];

	private float[] av = new float[0];

	internal static bool MaterialOn = true;

	private float[] tg = new float[0];

	private float[] tg2 = new float[0];

	internal static int BulgeMode = 1;

	internal static int BulgeRings = 10;

	internal static int BulgeSweeps = 14;

	internal static float BlurM = 0.02f;

	private float[] bb = new float[0];

	internal static bool DragOn = true;

	internal static float DragGrip = 1f;

	internal static float DragMaxM = 0.015f;

	internal static float DragHz = 5f;

	private SbV3[] dx = new SbV3[0];

	private SbV3[] dv = new SbV3[0];

	private SbV3[] dtg = new SbV3[0];

	private SbV3[] dtg2 = new SbV3[0];

	private SbV3[] vin = new SbV3[0];

	private int[] vinMark = new int[0];

	internal float DragMax;

	internal float BulgeMax;

	private float[] x = new float[0];

	private float[] xv = new float[0];

	private float[] u = new float[0];

	private float[] gk = new float[0];

	private float[] dist = new float[0];

	private int[] act = new int[0];

	private int[] actMark = new int[0];

	private int[] reg = new int[0];

	private int[] regMark = new int[0];

	private int[] blist = new int[0];

	private int[] bMark = new int[0];

	private int[] tMark = new int[0];

	private int actN;

	private int regN;

	private int bN;

	private int actStamp = 1;

	private int regStamp = 1;

	private int bStamp = 1;

	private SbMinHeap heap;

	internal static float WideDentM = 0.015f;

	internal int Touched => listCount;

	internal int Moving => actN;

	internal void Begin(float units, int points)
	{
		Units = units;
		Caps.Clear();
		listCount = 0;
		if (val.Length < points)
		{
			val = new float[points];
			list = new int[points];
			mark = new int[points];
			stamp = 0;
		}
		if (vin.Length < points)
		{
			vin = new SbV3[points];
			vinMark = new int[points];
		}
	}

	internal bool BeginBlock(SbV3 c, float rad)
	{
		if (Active.Length < Caps.Count)
		{
			Active = new int[Caps.Count + 8];
		}
		if (ActiveDist.Length < Active.Length)
		{
			ActiveDist = new float[Active.Length];
		}
		int num = 0;
		float num2 = rad + Units * 0.0001f;
		for (int i = 0; i < Caps.Count; i++)
		{
			SbV3 sbV = Caps.Lo[i];
			SbV3 sbV2 = Caps.Hi[i];
			if (!(c.x < sbV.x - num2) && !(c.x > sbV2.x + num2) && !(c.y < sbV.y - num2) && !(c.y > sbV2.y + num2) && !(c.z < sbV.z - num2) && !(c.z > sbV2.z + num2))
			{
				float nx;
				float ny;
				float nz;
				float s;
				float num3 = SbContactShape.Capsule(Caps, i, c.x, c.y, c.z, out nx, out ny, out nz, out s);
				if (num3 - rad <= 0f)
				{
					ActiveDist[num] = num3;
					Active[num++] = i;
				}
			}
		}
		ActiveCount = num;
		return num > 0;
	}

	internal void EndBlock()
	{
		ActiveCount = -1;
	}

	internal float DepthAt(SbV3 p, SbV3 n)
	{
		int num = ((ActiveCount >= 0) ? ActiveCount : Caps.Count);
		if (num == 0)
		{
			return 0f;
		}
		int[] active = Active;
		if (ActiveCount < 0)
		{
			if (Active.Length < Caps.Count)
			{
				Active = new int[Caps.Count + 8];
			}
			active = Active;
			for (int i = 0; i < num; i++)
			{
				active[i] = i;
			}
		}
		float nx;
		float ny;
		float nz;
		float vx;
		float vy;
		float vz;
		float share;
		SbV3 offset;
		float radius;
		float num2 = SbContactShape.Union(Caps, active, 0, num, BlendM * Units, p.x, p.y, p.z, out nx, out ny, out nz, out vx, out vy, out vz, out share, out offset, out radius);
		if (num2 >= 0f)
		{
			return 0f;
		}
		float num3 = SbContactShape.Side(offset, radius, n);
		if (num3 <= 0f)
		{
			return 0f;
		}
		return SbContactShape.Profile((0f - num2) / Units * share, RoundM, CapM) * Units * num3;
	}

	internal void Set(int id, float depth)
	{
		if (!(depth <= 0f))
		{
			if (mark[id] != stamp + 1)
			{
				mark[id] = stamp + 1;
				val[id] = 0f;
				list[listCount++] = id;
			}
			if (depth > val[id])
			{
				val[id] = depth;
			}
		}
	}

	internal void SetDrag(int id, SbV3 v)
	{
		if (id < vin.Length)
		{
			vin[id] = v;
			vinMark[id] = stamp + 1;
		}
	}

	internal SbV3 ShownDrag(int id)
	{
		if (id >= dx.Length)
		{
			return default(SbV3);
		}
		return dx[id];
	}

	internal void ResetMotion()
	{
		for (int i = 0; i < actN; i++)
		{
			int num = act[i];
			x[num] = (xv[num] = 0f);
			actMark[num] = 0;
			if (num < dx.Length)
			{
				dx[num] = (dv[num] = default(SbV3));
			}
		}
		actN = 0;
	}

	internal float Shown(int id)
	{
		if (id >= x.Length)
		{
			return 0f;
		}
		return x[id];
	}

	internal void Solve(SbContactSkin s, float dt)
	{
		int count = s.Count;
		if (count == 0)
		{
			return;
		}
		if (x.Length < count)
		{
			Array.Resize(ref x, count);
			Array.Resize(ref xv, count);
			u = new float[count];
			gk = new float[count];
			dist = new float[count];
			bb = new float[count];
			tg = new float[count];
			tg2 = new float[count];
			lp = new float[count];
			lip = new float[count];
			av = new float[count];
			Array.Resize(ref dx, count);
			Array.Resize(ref dv, count);
			dtg = new SbV3[count];
			dtg2 = new SbV3[count];
			int[] array = act;
			int num = actN;
			act = new int[count];
			actMark = new int[count];
			reg = new int[count];
			regMark = new int[count];
			blist = new int[count];
			bMark = new int[count];
			tMark = new int[count];
			heap = new SbMinHeap(count);
			actN = 0;
			for (int i = 0; i < num; i++)
			{
				int num2 = array[i];
				if (num2 < count)
				{
					act[actN++] = num2;
					actMark[num2] = actStamp;
				}
			}
		}
		if (this.val.Length < count)
		{
			return;
		}
		float bindPerMeter = s.BindPerMeter;
		float num3 = LambdaM * bindPerMeter;
		float num4 = num3 * num3;
		if (++regStamp == int.MaxValue)
		{
			Array.Clear(regMark, 0, regMark.Length);
			regStamp = 1;
		}
		if (++bStamp == int.MaxValue)
		{
			Array.Clear(bMark, 0, bMark.Length);
			Array.Clear(tMark, 0, tMark.Length);
			bStamp = 1;
		}
		regN = 0;
		int num5 = stamp + 1;
		for (int j = 0; j < listCount; j++)
		{
			int num6 = list[j];
			if (num6 < count)
			{
				regMark[num6] = regStamp;
				reg[regN++] = num6;
				u[num6] = this.val[num6];
			}
		}
		int k = 0;
		int num7 = 0;
		for (; k < Rings; k++)
		{
			int num8 = regN;
			for (int l = num7; l < num8; l++)
			{
				int num9 = reg[l];
				for (int m = s.Start[num9]; m < s.Start[num9 + 1]; m++)
				{
					int num10 = s.Nbr[m];
					if (regMark[num10] != regStamp)
					{
						regMark[num10] = regStamp;
						reg[regN++] = num10;
						u[num10] = 0f;
					}
				}
			}
			num7 = num8;
		}
		float[] array2 = (MaterialOn ? s.Give : null);
		float[] array3 = ((array2 != null) ? s.Tension : null);
		for (int n = 0; n < Sweeps; n++)
		{
			for (int num11 = 0; num11 < regN; num11++)
			{
				int num12 = reg[num11];
				if (s.Border[num12] <= 0f)
				{
					u[num12] = 0f;
					continue;
				}
				float num13 = 0f;
				float num14 = 0f;
				if (array3 != null)
				{
					for (int num15 = s.Start[num12]; num15 < s.Start[num12 + 1]; num15++)
					{
						int num16 = s.Nbr[num15];
						float num17 = s.EdgeW[num15] * 0.5f * (array3[num12] + array3[num16]);
						num14 += num17;
						if (regMark[num16] == regStamp)
						{
							num13 += num17 * u[num16];
						}
					}
				}
				else
				{
					for (int num18 = s.Start[num12]; num18 < s.Start[num12 + 1]; num18++)
					{
						int num19 = s.Nbr[num18];
						float num20 = s.EdgeW[num18];
						num14 += num20;
						if (regMark[num19] == regStamp)
						{
							num13 += num20 * u[num19];
						}
					}
				}
				float num21 = num4 * num13 / (num4 * num14 + ((array2 != null) ? (s.Area[num12] / array2[num12]) : s.Area[num12]));
				float num22 = ((mark[num12] == num5) ? this.val[num12] : 0f);
				u[num12] = ((num21 > num22) ? num21 : num22);
			}
		}
		if (ShapeV6)
		{
			for (int num23 = 0; num23 < OutwardPasses; num23++)
			{
				for (int num24 = 0; num24 < regN; num24++)
				{
					int num25 = reg[num24];
					if (s.Border[num25] <= 0f)
					{
						tg2[num24] = 0f;
						continue;
					}
					float num26 = 0f;
					float num27 = 0f;
					for (int num28 = s.Start[num25]; num28 < s.Start[num25 + 1]; num28++)
					{
						int num29 = s.Nbr[num28];
						float num30 = s.EdgeW[num28];
						num27 += num30;
						if (regMark[num29] == regStamp)
						{
							num26 += num30 * u[num29];
						}
					}
					float num31 = ((num27 > 0f) ? (num26 / num27) : 0f);
					tg2[num24] = ((num31 > u[num25]) ? num31 : u[num25]);
				}
				for (int num32 = 0; num32 < regN; num32++)
				{
					u[reg[num32]] = tg2[num32];
				}
			}
		}
		double num33 = 0.0;
		for (int num34 = 0; num34 < regN; num34++)
		{
			int num35 = reg[num34];
			num33 += (double)(s.Area[num35] * u[num35]);
		}
		float num36 = ReachM * bindPerMeter;
		float num37 = RiseM * bindPerMeter;
		float num38 = BorderFadeM * bindPerMeter;
		float num39 = 2.2f * num36;
		double num40 = 0.0;
		bN = 0;
		if (num33 > 0.0 && Keep > 0f && BulgeMode == 1)
		{
			for (int num41 = 0; num41 < regN; num41++)
			{
				int num42 = reg[num41];
				bMark[num42] = bStamp;
				blist[bN++] = num42;
				bb[num42] = u[num42];
			}
			int num43 = 0;
			int num44 = 0;
			for (; num43 < BulgeRings; num43++)
			{
				int num45 = bN;
				for (int num46 = num44; num46 < num45; num46++)
				{
					int num47 = blist[num46];
					for (int num48 = s.Start[num47]; num48 < s.Start[num47 + 1]; num48++)
					{
						int num49 = s.Nbr[num48];
						if (bMark[num49] != bStamp)
						{
							bMark[num49] = bStamp;
							blist[bN++] = num49;
							bb[num49] = 0f;
						}
					}
				}
				num44 = num45;
			}
			float num50 = BlurM * bindPerMeter * BlurM * bindPerMeter;
			for (int num51 = 0; num51 < BulgeSweeps; num51++)
			{
				for (int num52 = 0; num52 < bN; num52++)
				{
					int num53 = blist[num52];
					if (s.Border[num53] <= 0f)
					{
						bb[num53] = 0f;
						continue;
					}
					float num54 = 0f;
					float num55 = 0f;
					float num56 = ((regMark[num53] == regStamp) ? u[num53] : 0f);
					for (int num57 = s.Start[num53]; num57 < s.Start[num53 + 1]; num57++)
					{
						int num58 = s.Nbr[num57];
						float num59 = s.EdgeW[num57];
						num55 += num59;
						if (bMark[num58] == bStamp)
						{
							num54 += num59 * bb[num58];
						}
					}
					bb[num53] = (s.Area[num53] * num56 + num50 * num54) / (s.Area[num53] + num50 * num55);
				}
			}
			for (int num60 = 0; num60 < bN; num60++)
			{
				int num61 = blist[num60];
				float num62 = ((regMark[num61] == regStamp) ? u[num61] : 0f);
				float num63 = bb[num61] - num62;
				if (num63 <= 0f || mark[num61] == num5)
				{
					gk[num61] = 0f;
					continue;
				}
				float num64 = s.Border[num61] / num38;
				num63 *= ((num64 >= 1f) ? 1f : (num64 * num64 * (3f - 2f * num64)));
				if (array2 != null)
				{
					num63 *= array2[num61];
				}
				gk[num61] = num63;
				num40 += (double)(s.Area[num61] * num63);
			}
		}
		else if (num33 > 0.0 && Keep > 0f)
		{
			heap.Clear();
			for (int num65 = 0; num65 < listCount; num65++)
			{
				int num66 = list[num65];
				if (num66 < count)
				{
					dist[num66] = 0f;
					tMark[num66] = bStamp;
					heap.Push(num66, 0f);
				}
			}
			int i2;
			float k2;
			while (heap.Pop(out i2, out k2))
			{
				if (bMark[i2] == bStamp || k2 > dist[i2])
				{
					continue;
				}
				bMark[i2] = bStamp;
				blist[bN++] = i2;
				for (int num67 = s.Start[i2]; num67 < s.Start[i2 + 1]; num67++)
				{
					int num68 = s.Nbr[num67];
					if (bMark[num68] != bStamp)
					{
						float num69 = k2 + s.EdgeLen[num67];
						if (!(num69 > num39) && (tMark[num68] != bStamp || num69 < dist[num68]))
						{
							tMark[num68] = bStamp;
							dist[num68] = num69;
							heap.Push(num68, num69);
						}
					}
				}
			}
			for (int num70 = 0; num70 < bN; num70++)
			{
				int num71 = blist[num70];
				float num72 = dist[num71];
				float num73 = num72 / num37;
				float num74 = s.Border[num71] / num38;
				float num75 = ((num73 >= 1f) ? 1f : (num73 * num73 * (3f - 2f * num73)));
				float num76 = ((num74 >= 1f) ? 1f : (num74 * num74 * (3f - 2f * num74)));
				float num77 = num72 / num39;
				float num78 = ((num77 >= 1f) ? 0f : (1f - num77 * num77 * (3f - 2f * num77)));
				float num79 = num75 * num76 * num78 * (float)Math.Exp((0f - num72) / num36);
				gk[num71] = num79;
				num40 += (double)(s.Area[num71] * num79);
			}
		}
		float num80 = ((num40 > 1E-20) ? ((float)((double)Keep * num33 / num40)) : 0f);
		BulgeMax = 0f;
		float num81 = 0f;
		if (ShapeV6 && num33 > 0.0 && Keep > 0f)
		{
			for (int num82 = 0; num82 < regN; num82++)
			{
				int num83 = reg[num82];
				float num84 = 0f;
				float num85 = 0f;
				for (int num86 = s.Start[num83]; num86 < s.Start[num83 + 1]; num86++)
				{
					int num87 = s.Nbr[num86];
					float num88 = s.EdgeW[num86];
					num85 += num88;
					if (regMark[num87] == regStamp)
					{
						num84 += num88 * u[num87];
					}
				}
				av[num83] = ((num85 > 0f) ? (num84 / num85) : 0f);
			}
			double num89 = 0.0;
			for (int num90 = 0; num90 < regN; num90++)
			{
				int num91 = reg[num90];
				lip[num91] = 0f;
				if (mark[num91] == num5 || s.Border[num91] <= 0f)
				{
					continue;
				}
				float num92 = 0f;
				float num93 = 0f;
				float num94 = 0f;
				for (int num95 = s.Start[num91]; num95 < s.Start[num91 + 1]; num95++)
				{
					int num96 = s.Nbr[num95];
					float num97 = s.EdgeW[num95];
					num93 += num97;
					if (regMark[num96] == regStamp)
					{
						num92 += num97 * av[num96];
						if (u[num96] > num94)
						{
							num94 = u[num96];
						}
					}
				}
				float num98 = Kappa * (((num93 > 0f) ? (num92 / num93) : 0f) - u[num91]);
				if (!(num98 <= 0f))
				{
					float num99 = LipCap * num94;
					if (num98 > num99)
					{
						num98 = num99;
					}
					float num100 = s.Border[num91] / num38;
					num98 *= ((num100 >= 1f) ? 1f : (num100 * num100 * (3f - 2f * num100)));
					if (array2 != null)
					{
						num98 *= array2[num91];
					}
					lip[num91] = num98;
					num89 += (double)(s.Area[num91] * num98);
				}
			}
			if (num89 > 1E-20)
			{
				double num101 = (double)(LipShare * Keep) * num33;
				num81 = (float)Math.Min(1.0, num101 / num89);
				double num102 = (double)num81 * num89;
				num80 = ((num40 > 1E-20) ? ((float)(Math.Max(0.0, (double)Keep * num33 - num102) / num40)) : 0f);
			}
		}
		for (int num103 = 0; num103 < regN; num103++)
		{
			int num104 = reg[num103];
			if (actMark[num104] != actStamp)
			{
				actMark[num104] = actStamp;
				act[actN++] = num104;
			}
		}
		for (int num105 = 0; num105 < bN; num105++)
		{
			int num106 = blist[num105];
			if (actMark[num106] != actStamp)
			{
				actMark[num106] = actStamp;
				act[actN++] = num106;
			}
		}
		for (int num107 = 0; num107 < actN; num107++)
		{
			int num108 = act[num107];
			tg[num108] = ((regMark[num108] == regStamp) ? (u[num108] - (ShapeV6 ? (lip[num108] * num81) : 0f)) : 0f) - ((bMark[num108] == bStamp) ? (gk[num108] * num80) : 0f);
		}
		for (int num109 = 0; num109 < 2 * (ShapeV6 ? V6RelaxPairs : RelaxPairs); num109++)
		{
			if (RelaxBending)
			{
				for (int num110 = 0; num110 < actN; num110++)
				{
					int num111 = act[num110];
					float num112 = 0f;
					int num113 = 0;
					for (int num114 = s.Start[num111]; num114 < s.Start[num111 + 1]; num114++)
					{
						int num115 = s.Nbr[num114];
						if (actMark[num115] == actStamp)
						{
							num112 += tg[num115];
						}
						num113++;
					}
					lp[num111] = ((num113 > 0) ? (num112 / (float)num113 - tg[num111]) : 0f);
				}
				for (int num116 = 0; num116 < actN; num116++)
				{
					int num117 = act[num116];
					if (s.Border[num117] <= 0f)
					{
						tg2[num116] = 0f;
						continue;
					}
					float num118 = 0f;
					int num119 = 0;
					for (int num120 = s.Start[num117]; num120 < s.Start[num117 + 1]; num120++)
					{
						int num121 = s.Nbr[num120];
						if (actMark[num121] == actStamp)
						{
							num118 += lp[num121];
						}
						num119++;
					}
					tg2[num116] = ((num119 > 0) ? (tg[num117] - 0.2f * (num118 / (float)num119 - lp[num117])) : tg[num117]);
				}
			}
			else
			{
				float num122 = (((num109 & 1) == 0) ? 0.6f : (-0.62f));
				for (int num123 = 0; num123 < actN; num123++)
				{
					int num124 = act[num123];
					if (s.Border[num124] <= 0f)
					{
						tg2[num123] = 0f;
						continue;
					}
					float num125 = 0f;
					int num126 = 0;
					for (int num127 = s.Start[num124]; num127 < s.Start[num124 + 1]; num127++)
					{
						int num128 = s.Nbr[num127];
						if (actMark[num128] == actStamp)
						{
							num125 += tg[num128];
						}
						num126++;
					}
					tg2[num123] = ((num126 > 0) ? (tg[num124] + num122 * (num125 / (float)num126 - tg[num124])) : tg[num124]);
				}
			}
			for (int num129 = 0; num129 < actN; num129++)
			{
				tg[act[num129]] = tg2[num129];
			}
			if ((num109 & 1) != 1 || !(RelaxTolM >= 0f))
			{
				continue;
			}
			float num130 = RelaxTolM * Units;
			for (int num131 = 0; num131 < actN; num131++)
			{
				int num132 = act[num131];
				if (mark[num132] == num5 && tg[num132] < this.val[num132] - num130)
				{
					tg[num132] = this.val[num132] - num130;
				}
			}
		}
		if (KeepFinal && Keep > 0f && num80 > 0f)
		{
			double num133 = 0.0;
			double num134 = 0.0;
			double num135 = 0.0;
			for (int num136 = 0; num136 < actN; num136++)
			{
				int num137 = act[num136];
				double num138 = s.Area[num137] * tg[num137];
				num133 += num138;
				if (num138 > 0.0)
				{
					num134 += num138;
				}
				if (mark[num137] != num5 && bMark[num137] == bStamp)
				{
					num135 += (double)(s.Area[num137] * gk[num137]);
				}
			}
			double num139 = num133 - (double)(1f - Keep) * num134;
			if (num135 > 1E-20)
			{
				float num140 = (float)(num139 / num135);
				for (int num141 = 0; num141 < actN; num141++)
				{
					int num142 = act[num141];
					if (mark[num142] != num5 && bMark[num142] == bStamp)
					{
						tg[num142] -= num140 * gk[num142];
					}
				}
			}
		}
		float num143 = (float)Math.PI * 2f * Hz;
		float zeta = Zeta;
		float num144 = num143 * (float)Math.Sqrt(Math.Max(0.0001f, 1f - zeta * zeta));
		float num145 = Math.Min(Math.Max(0f, dt), 0.1f);
		float num146 = (float)Math.Exp((0f - zeta) * num143 * num145);
		float num147 = (float)Math.Cos(num144 * num145);
		float num148 = (float)Math.Sin(num144 * num145);
		int num149 = 0;
		float num150 = 1E-05f * bindPerMeter;
		DragMax = 0f;
		int num151 = stamp + 1;
		if (DragOn || dx.Length >= count)
		{
			float val = DragMaxM * Units;
			for (int num152 = 0; num152 < actN; num152++)
			{
				int num153 = act[num152];
				if (DragOn && mark[num153] == num5 && vinMark[num153] == num151)
				{
					SbV3 sbV = dx[num153] + vin[num153] * num145;
					float num154 = (float)Math.Sqrt(sbV.Sqr);
					float num155 = Math.Min(DragGrip * this.val[num153], val);
					if (num154 > num155)
					{
						sbV *= num155 / num154;
					}
					dx[num153] = sbV;
					dv[num153] = vin[num153];
					dtg[num153] = sbV;
				}
				else
				{
					dtg[num153] = ((mark[num153] == num5) ? dx[num153] : default(SbV3));
				}
			}
			for (int num156 = 0; num156 < 2 * RelaxPairs; num156++)
			{
				float num157 = (((num156 & 1) == 0) ? 0.6f : (-0.62f));
				for (int num158 = 0; num158 < actN; num158++)
				{
					int num159 = act[num158];
					if (s.Border[num159] <= 0f)
					{
						dtg2[num158] = default(SbV3);
						continue;
					}
					SbV3 sbV2 = default(SbV3);
					int num160 = 0;
					for (int num161 = s.Start[num159]; num161 < s.Start[num159 + 1]; num161++)
					{
						int num162 = s.Nbr[num161];
						if (actMark[num162] == actStamp)
						{
							sbV2 += dtg[num162];
						}
						num160++;
					}
					dtg2[num158] = ((num160 > 0) ? (dtg[num159] + (sbV2 * (1f / (float)num160) - dtg[num159]) * num157) : dtg[num159]);
				}
				for (int num163 = 0; num163 < actN; num163++)
				{
					int num164 = act[num163];
					if (mark[num164] != num5)
					{
						dtg[num164] = dtg2[num163];
					}
				}
			}
			float num165 = (float)Math.PI * 2f * DragHz;
			float num166 = (float)Math.Exp((0f - num165) * num145);
			for (int num167 = 0; num167 < actN; num167++)
			{
				int num168 = act[num167];
				if (mark[num168] == num5)
				{
					if (dx[num168].Sqr > DragMax * DragMax)
					{
						DragMax = (float)Math.Sqrt(dx[num168].Sqr);
					}
					continue;
				}
				SbV3 sbV3 = dx[num168] - dtg[num168];
				SbV3 sbV4 = dv[num168];
				SbV3 sbV5 = sbV4 + sbV3 * num165;
				dx[num168] = dtg[num168] + (sbV3 + sbV5 * num145) * num166;
				dv[num168] = (sbV4 - sbV5 * (num165 * num145)) * num166;
				if (dx[num168].Sqr > DragMax * DragMax)
				{
					DragMax = (float)Math.Sqrt(dx[num168].Sqr);
				}
			}
		}
		for (int num169 = 0; num169 < actN; num169++)
		{
			int num170 = act[num169];
			bool num171 = regMark[num170] == regStamp;
			bool flag = bMark[num170] == bStamp;
			float num172 = tg[num170];
			float num173 = x[num170] - num172;
			float num174 = xv[num170];
			if (array2 != null)
			{
				float num175 = num143 / (float)Math.Sqrt(Math.Max(0.2f, array2[num170]));
				float num176 = num175 * (float)Math.Sqrt(Math.Max(0.0001f, 1f - zeta * zeta));
				float num177 = (float)Math.Exp((0f - zeta) * num175 * num145);
				float num178 = (float)Math.Cos(num176 * num145);
				float num179 = (float)Math.Sin(num176 * num145);
				x[num170] = num172 + num177 * (num173 * num178 + (num174 + zeta * num175 * num173) / num176 * num179);
				xv[num170] = num177 * (num174 * num178 - (num175 * num175 * num173 + zeta * num175 * num174) / num176 * num179);
			}
			else
			{
				x[num170] = num172 + num146 * (num173 * num147 + (num174 + zeta * num143 * num173) / num144 * num148);
				xv[num170] = num146 * (num174 * num147 - (num143 * num143 * num173 + zeta * num143 * num174) / num144 * num148);
			}
			if (mark[num170] == num5 && x[num170] < num172)
			{
				x[num170] = num172;
				if (xv[num170] < 0f)
				{
					xv[num170] = 0f;
				}
			}
			if (0f - x[num170] > BulgeMax)
			{
				BulgeMax = 0f - x[num170];
			}
			if (num171 || flag || Math.Abs(x[num170]) > num150 || Math.Abs(xv[num170]) > num150 * 10f || (num170 < dx.Length && (dx[num170].Sqr > num150 * num150 || dv[num170].Sqr > num150 * num150 * 100f)))
			{
				act[num149++] = num170;
				continue;
			}
			x[num170] = (xv[num170] = 0f);
			actMark[num170] = 0;
			if (num170 < dx.Length)
			{
				dx[num170] = (dv[num170] = default(SbV3));
			}
		}
		actN = num149;
	}

	internal void End()
	{
		stamp++;
		listCount = 0;
		if (stamp > 2147483643)
		{
			Array.Clear(mark, 0, mark.Length);
			stamp = 0;
		}
	}

	internal SbV3 Direction(SbV3 n, SbV3 wide, float d)
	{
		float num = d / (WideDentM * Units);
		num = ((num <= 0f) ? 0f : ((num >= 1f) ? 1f : (num * num * (3f - 2f * num))));
		SbV3 sbV = n * (1f - num) + wide * num;
		float num2 = (float)Math.Sqrt(sbV.Sqr);
		if (!(num2 > 1E-06f))
		{
			return n * -1f;
		}
		return sbV * (-1f / num2);
	}
}
