using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public static class UniTaskTMPTextExtensions
{
	/// <summary>
	/// This dictionary holds scheduled text mesh updates.
	/// </summary>
	private static readonly Dictionary<TMP_Text, string> textMeshUpdates = new(20);

	/// <summary>
	/// Delay in milliseconds for processing updates (~15fps)
	/// </summary>
	private const int updateDelay = 66;

	/// <summary>
	/// Cts that gets canceled when the game stops to prevent memory leaks.
	/// </summary>
	
	private static CancellationTokenSource gameStoppedCts;
	/// <summary>
	/// Handle to prevent memory leaks when the game stops.
	/// </summary>
	private static Action handle;

	/// <summary>
	/// Initializes the TextMeshScheduler to process text mesh updates.
	/// This method is called when the game starts and sets up a coroutine to process updates.
	/// It uses UniTask to run the coroutine in a more performant way.
	/// </summary>
	[RuntimeInitializeOnLoadMethod]
	private static void init()
	{
		if (gameStoppedCts != null)
		{
			gameStoppedCts.Cancel();
			gameStoppedCts.Dispose();
		}
		gameStoppedCts = new CancellationTokenSource();
		handle = () => gameStoppedCts.Cancel();

		Application.quitting += handle;
		processUpdates().Forget();
	}

	/// <summary>
	/// Uses the TextMeshScheduler to schedule text mesh updates in a more performant fashion.
	/// TextMeshScheduler must be a manager in the scene.
	/// </summary>
	/// <param name="_tmp">Text Mesh Pro Text to set text in</param>
	/// <param name="_newText">The text to set into the TMP_Text</param>
	public static void ScheduleText(this TMP_Text _tmp, string _newText)
	{
		if (!_tmp) { return; }
		if (_newText != _tmp.text) { textMeshUpdates[_tmp] = _newText; }
		else { textMeshUpdates.Remove(_tmp); }
	}

	/// <summary>
	/// This coroutine processes the scheduled text mesh updates.
	/// </summary>
	private static async UniTask processUpdates()
	{
		try
		{
			while (true)
			{
				if (textMeshUpdates.Count > 0)
				{
					//we get the first key, update it, and remove it from the list
					var _curTextMesh = textMeshUpdates.Keys.First();
					//we get the new text
					var _newText = textMeshUpdates[_curTextMesh];

					if (_curTextMesh &&
					    _curTextMesh.text != _newText) { _curTextMesh.SetText(_newText); }

					textMeshUpdates.Remove(_curTextMesh);
				}
				await UniTask.Delay(updateDelay, cancellationToken: gameStoppedCts.Token);
			}
		}
		catch (OperationCanceledException)
		{ // ignored as this will run on game end
		}
		finally
		{
			Application.quitting -= handle;
			gameStoppedCts?.Dispose(); //we dont cancel as we already canceled beforehand
			gameStoppedCts = null;
		}
	}
}