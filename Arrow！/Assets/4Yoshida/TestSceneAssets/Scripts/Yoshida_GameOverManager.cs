using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Yoshida.TestScene
{
    /// <summary>
    /// 勝敗を管理する。シーンに 1 つ置き、各プレイヤーに Yoshida_GameOverTrigger を付けるだけで動く。
    /// ・1 人プレイ … 負けたらゲームオーバー
    /// ・2 人以上 … 最後まで残ったプレイヤーの勝ち（lastPlayerStandingWins が ON のとき）
    /// UI はどれも未設定でよく、設定したものだけ更新する。
    /// </summary>
    public class Yoshida_GameOverManager : MonoBehaviour
    {
        [Header("UI（どれも未設定でOK）")]
        [Tooltip("ゲーム終了時に必ず表示するパネル")]
        [SerializeField] private GameObject gameOverPanel;

        [Tooltip("結果を表示するテキスト")]
        [FormerlySerializedAs("WinText")]
        [SerializeField] private TMP_Text resultText;

        [Tooltip("勝者の画像を表示する Image")]
        [FormerlySerializedAs("WinnerImage")]
        [SerializeField] private Image winnerImage;

        [Tooltip("勝者がいるときの文字。{0} が勝者の名前に置き換わる")]
        [SerializeField] private string winMessage = "{0}勝利！";

        [Tooltip("勝者がいないとき（1 人プレイで負けた・全員同時に負けた）の文字")]
        [SerializeField] private string noWinnerMessage = "GAME OVER";

        [Tooltip("結果テキストを勝者の色にする")]
        [SerializeField] private bool useWinnerColor = true;

        [Header("ルール")]
        [Tooltip("ON: 残りが 1 人になった時点で終了（対戦向け）\nOFF: 誰か 1 人でも負けたら終了")]
        [SerializeField] private bool lastPlayerStandingWins = true;

        [Tooltip("まだゲームが続く場合、負けたプレイヤーを非表示にする")]
        [SerializeField] private bool hideDefeatedPlayers = true;

        [Tooltip("終了時にゲームを止める（Time.timeScale = 0）")]
        [SerializeField] private bool pauseOnGameOver = true;

        [Header("イベント")]
        [Tooltip("ゲーム終了時に呼ばれる（BGM 停止など）")]
        [SerializeField] private UnityEvent onGameOver = new UnityEvent();

        private readonly List<Yoshida_GameOverTrigger> players = new List<Yoshida_GameOverTrigger>();
        private readonly List<Yoshida_GameOverTrigger> survivors = new List<Yoshida_GameOverTrigger>();
        private bool pausedByThisManager;

        /// <summary>ゲーム終了時に勝者（いなければ null）を渡して呼ばれる。スクリプトから使う用。</summary>
        public event Action<Yoshida_GameOverTrigger> GameEnded;

        public bool IsGameOver { get; private set; }
        public Yoshida_GameOverTrigger Winner { get; private set; }
        public IReadOnlyList<Yoshida_GameOverTrigger> Players => players;

        private void Awake()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (pausedByThisManager && Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }
        }

        public void Register(Yoshida_GameOverTrigger player)
        {
            if (player != null && !players.Contains(player))
            {
                players.Add(player);
            }
        }

        public void Unregister(Yoshida_GameOverTrigger player)
        {
            players.Remove(player);
        }

        /// <summary>loser が負けたことを報告する。終了条件を満たしたらゲームを終わらせる。</summary>
        public void GameOver(Yoshida_GameOverTrigger loser)
        {
            if (IsGameOver)
            {
                return;
            }

            if (loser != null)
            {
                Register(loser);
                loser.MarkDefeated();
            }

            survivors.Clear();
            foreach (Yoshida_GameOverTrigger player in players)
            {
                if (player != null && !player.IsDefeated)
                {
                    survivors.Add(player);
                }
            }

            if (lastPlayerStandingWins && survivors.Count >= 2)
            {
                // まだ 2 人以上残っているのでゲーム続行。
                if (hideDefeatedPlayers && loser != null)
                {
                    loser.gameObject.SetActive(false);
                }

                return;
            }

            EndGame(survivors.Count == 1 ? survivors[0] : null);
        }

        /// <summary>勝者を指定してゲームを終わらせる（null なら勝者なし）。タイムアップなどに使う。</summary>
        public void EndGame(Yoshida_GameOverTrigger winner)
        {
            if (IsGameOver)
            {
                return;
            }

            IsGameOver = true;
            Winner = winner;
            ShowResult(winner);

            if (pauseOnGameOver)
            {
                pausedByThisManager = true;
                Yoshida_SceneUtility.Pause();
            }

            onGameOver.Invoke();
            GameEnded?.Invoke(winner);
        }

        private void ShowResult(Yoshida_GameOverTrigger winner)
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }

            if (winner != null && winner.WinPanel != null)
            {
                winner.WinPanel.SetActive(true);
            }

            if (resultText != null)
            {
                resultText.text = winner != null
                    ? winMessage.Replace("{0}", winner.DisplayName)
                    : noWinnerMessage;

                if (winner != null && useWinnerColor)
                {
                    resultText.color = winner.PlayerColor;
                }
            }

            if (winnerImage != null)
            {
                Sprite sprite = winner != null ? winner.Portrait : null;
                winnerImage.sprite = sprite;
                winnerImage.enabled = sprite != null;
            }
        }
    }
}
