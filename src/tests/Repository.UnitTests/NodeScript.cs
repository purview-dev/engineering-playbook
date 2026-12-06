using System.ComponentModel;
using System.Diagnostics;

namespace Purview.EngineeringPlaybook.Repository;

/// <summary>
/// Runs a Node script that ships inside one of this repository's skills, as a real subprocess, so the
/// rules a skill states are exercised against the code that ships rather than against a copy of it.
/// </summary>
/// <remarks>
/// <para>
/// The scripts are Node, not shell, so there is no PowerShell edition and no Bash edition to keep in
/// step — that is the cross-platform answer, and this helper is what stops it drifting back into one.
/// It spawns the same way on Windows and on Linux: <c>node</c>, the script, and arguments. No shell,
/// no <c>PATH</c> shim, no quoting rules to differ per platform.
/// </para>
/// <para>
/// <b>Node is a soft dependency.</b> Where it is absent the calling test skips with a reason instead
/// of failing, because a .NET pipeline should not require a JavaScript runtime in order to prove a
/// .NET rule. It is not vacuous here: <c>just org-inventory</c> and <c>just versions-check</c> need it.
/// </para>
/// </remarks>
static class NodeScript
{
	/// <summary>Whether <c>node</c> can be started at all.</summary>
	internal static bool IsAvailable { get; } = Detect();

	/// <summary>Why a calling test skips when Node is missing.</summary>
	internal const string Missing =
		"node is not on PATH, so the skill script cannot be started; the assertions were not run.";

	/// <summary>Builds the path to a script inside a skill's folder.</summary>
	/// <param name="segments">The path below <c>skills/</c>, for example the skill, <c>scripts</c> and the file.</param>
	/// <returns>The absolute path to the script.</returns>
	internal static string Path(params string[] segments) =>
		System.IO.Path.Combine([RepositoryLayout.SkillsDirectory, .. segments]);

	/// <summary>Runs the script with no shell, and returns both streams whatever it exited with.</summary>
	/// <param name="scriptPath">The script to run.</param>
	/// <param name="arguments">Its arguments, in order.</param>
	/// <param name="workingDirectory">The directory it runs from.</param>
	/// <param name="cancellationToken">Cancels the run.</param>
	/// <returns>The exit code and both streams.</returns>
	internal static async Task<Result> RunAsync(
		string scriptPath,
		IReadOnlyList<string> arguments,
		string workingDirectory,
		CancellationToken cancellationToken
	)
	{
		ProcessStartInfo start = new("node")
		{
			WorkingDirectory = workingDirectory,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false,
		};

		start.ArgumentList.Add(scriptPath);
		foreach (var argument in arguments)
		{
			start.ArgumentList.Add(argument);
		}

		using var process = Process.Start(start) ?? throw new InvalidOperationException("node could not be started.");

		var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
		var standardError = process.StandardError.ReadToEndAsync(cancellationToken);
		await process.WaitForExitAsync(cancellationToken);

		return new Result(process.ExitCode, await standardOutput, await standardError);
	}

	/// <summary>Reports whether <c>node</c> can be started.</summary>
	/// <returns>True when it runs and exits cleanly.</returns>
	static bool Detect()
	{
		try
		{
			using var process = Process.Start(
				new ProcessStartInfo("node")
				{
					ArgumentList = { "--version" },
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					UseShellExecute = false,
				}
			);

			if (process is null)
			{
				return false;
			}

			process.WaitForExit();
			return process.ExitCode == 0;
		}
		catch (Win32Exception)
		{
			return false;
		}
	}

	/// <summary>One script run.</summary>
	/// <param name="ExitCode">The process exit code.</param>
	/// <param name="StandardOutput">What it wrote to stdout.</param>
	/// <param name="StandardError">What it wrote to stderr.</param>
	internal sealed record Result(int ExitCode, string StandardOutput, string StandardError);
}
