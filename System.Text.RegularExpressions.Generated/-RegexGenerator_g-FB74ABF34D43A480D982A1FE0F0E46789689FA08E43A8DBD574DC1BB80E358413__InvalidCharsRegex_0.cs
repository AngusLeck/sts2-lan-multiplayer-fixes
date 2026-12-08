using System.CodeDom.Compiler;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "9.0.15.404")]
internal sealed class _003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__InvalidCharsRegex_0 : Regex
{
	private sealed class RunnerFactory : RegexRunnerFactory
	{
		private sealed class Runner : RegexRunner
		{
			protected override void Scan(ReadOnlySpan<char> inputSpan)
			{
				if (TryFindNextPossibleStartingPosition(inputSpan))
				{
					int num = runtextpos;
					Capture(0, num, runtextpos = num + 1);
				}
			}

			private bool TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)
			{
				int num = runtextpos;
				if ((uint)num < (uint)inputSpan.Length)
				{
					int num2 = inputSpan.Slice(num).IndexOfAny(_003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__Utilities.s_ascii_FFFFFFFF7C8C00FC00000050010000B8);
					if (num2 >= 0)
					{
						runtextpos = num + num2;
						return true;
					}
				}
				runtextpos = inputSpan.Length;
				return false;
			}
		}

		protected override RegexRunner CreateInstance()
		{
			return new Runner();
		}
	}

	internal static readonly _003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__InvalidCharsRegex_0 Instance = new _003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__InvalidCharsRegex_0();

	private _003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__InvalidCharsRegex_0()
	{
		pattern = "[\\x00-\\x1F\\x7F<>:\"/\\\\|?*\\x0B\\x0C\\x0D&;`#$%^+={}]";
		roptions = RegexOptions.None;
		Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__Utilities.s_defaultTimeout);
		internalMatchTimeout = _003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__Utilities.s_defaultTimeout;
		factory = new RunnerFactory();
		capsize = 1;
	}
}
