using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using TMPro;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }
public enum PieceColor { White, Black }
public class ChessPiece
{
    public PieceType Type;
    public PieceColor Color;
    public GameObject PieceObject;
    public int SquareIndex; // 0 (a1) to 63 (h8)
    public bool HasMoved;
}


public class UserStats
{
    public string Username;
    public int Score;
    public int IllegalAttempts;
}

public class ChessGameManager : MonoBehaviour, IChatReceiver
{

    public TMP_InputField inputField;
    public Sprite meSprite;
    [SerializeField] private TMP_Text playersMoveTMP;


    [SerializeField] GameObject chessPiecePrefab;
    [Header("Board References")]
    [SerializeField] private Transform boardParent; // Drag the parent object containing the 64 squares here!
    private RectTransform[] boardRectTransform; // 64 board squares starting from a1 to h8

    [Header("White Pieces")]
    [SerializeField] Sprite whitePawnSprite;
    [SerializeField] Sprite whiteRookSprite;
    [SerializeField] Sprite whiteKnightSprite;
    [SerializeField] Sprite whiteBishopSprite;
    [SerializeField] Sprite whiteQueenSprite;
    [SerializeField] Sprite whiteKingSprite;

    [Header("Black Pieces")]
    [SerializeField] Sprite blackPawnSprite;
    [SerializeField] Sprite blackRookSprite;
    [SerializeField] Sprite blackKnightSprite;
    [SerializeField] Sprite blackBishopSprite;
    [SerializeField] Sprite blackQueenSprite;
    [SerializeField] Sprite blackKingSprite;

    [Header("Highlight Settings")]
    [SerializeField] private Image highlightPrefab; // A simple UI Image with a semi-transparent yellow color
    private GameObject fromHighlightInstance;
    private GameObject toHighlightInstance;
    [Header("Centipawn Meter")]
    [SerializeField] private Slider cpSlider;
    [SerializeField] private TMP_Text cpLabel;
    [SerializeField] private int cpMax = 1000; // centipawn value that maps to full slider
    [SerializeField] private float cpAnimDuration = 0.5f;

    [Header("Bot & Game Settings")]
    public string stockfishPath = "StreamingAssets/stockfish.exe";
    [Range(0, 20)] public int botSkillLevel = 5; // 0 = Easy, 20 = Grandmaster
    public int illegalMovePenalty = -20;
    public float botMoveDelay = 1.0f;

    // Game Logic
    private ChessPiece[] board = new ChessPiece[64]; // Internal 8x8 representation (0-63)
    private bool isWhiteTurn = true;
    private bool isProcessingTurn = false;
    private Process stockfishProcess;
    private bool gameOver = false;


    // Viewer Leaderboard
    private Dictionary<string, UserStats> leaderboard = new Dictionary<string, UserStats>();
    // Actions posted from background threads (e.g. Stockfish output) to be executed on main thread
    private readonly Queue<Action> mainThreadActions = new Queue<Action>();
    // En-passant tracking: target square and which color may capture on the immediate next move
    private int? enPassantTarget = null;
    private PieceColor? enPassantAvailableFor = null;
    // Last special message set by ExecuteMoveOnBoard (promotion/en-passant) so callers can avoid overwriting
    private string lastSpecialMessage = null;
    // Stockfish evaluation helper state
    private Action<int?, string> pendingEvalCallback = null;
    private int? currentEvalScore = null; // in centipawns, from white perspective
    //private string currentEvalBestMove = null;
    private readonly object evalLock = new object();
    private bool evalInProgress => pendingEvalCallback != null;

    private void Start()
    {
        InstantiateBoard();
        InitStockfish();
    }
    void Awake()
    {
        GetBoardSquaresFromParent();
    }

    private void GetBoardSquaresFromParent()
    {
        // Create an array for the 64 children
        boardRectTransform = new RectTransform[boardParent.childCount];

        for (int i = 0; i < boardParent.childCount; i++)
        {
            boardRectTransform[i] = boardParent.GetChild(i) as RectTransform;
        }

        UnityEngine.Debug.Log($"Loaded {boardRectTransform.Length} board squares from parent!");
    }
    private void Update()
    {
        // Optional Debug testing via InputField
        if (Input.GetKeyDown(KeyCode.Return) && inputField != null && !string.IsNullOrEmpty(inputField.text))
        {
            OnChatReceived("LocalPlayer", inputField.text);
            inputField.text = "";
            inputField.ActivateInputField();
        }

        // Execute any actions enqueued by background threads
        if (mainThreadActions.Count > 0)
        {
            lock (mainThreadActions)
            {
                while (mainThreadActions.Count > 0)
                {
                    try
                    {
                        mainThreadActions.Dequeue().Invoke();
                    }
                    catch (Exception ex)
                    {
                        UnityEngine.Debug.LogError($"Error executing main-thread action: {ex}");
                    }
                }
            }
        }
    }

    #region Board Setup & Visuals
    private void InstantiateBoard()
    {
        // Standard initial position arrangement (Indices 0..15 = White, 48..63 = Black)
        PieceType[] backline = new PieceType[]
        {
            PieceType.Rook, PieceType.Knight, PieceType.Bishop, PieceType.Queen,
            PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook
        };

        // White Backline & Pawns (a1..h2 -> indices 0..15)
        for (int i = 0; i < 8; i++)
        {
            SpawnPiece(backline[i], PieceColor.White, i);       // Rank 1 (a1 - h1)
            SpawnPiece(PieceType.Pawn, PieceColor.White, i + 8); // Rank 2 (a2 - h2)
        }

        // Black Pawns & Backline (a7..h8 -> indices 48..63)
        for (int i = 0; i < 8; i++)
        {
            SpawnPiece(PieceType.Pawn, PieceColor.Black, i + 48); // Rank 7 (a7 - h7)
            SpawnPiece(backline[i], PieceColor.Black, i + 56);   // Rank 8 (a8 - h8)
        }
    }
    public void UpdateMoveHighlights(int fromIndex, int toIndex)
    {
        // Clear old highlights if they exist
        if (fromHighlightInstance != null) Destroy(fromHighlightInstance);
        if (toHighlightInstance != null) Destroy(toHighlightInstance);

        // Instantiate new highlights on the target square transforms
        Transform fromSquare = boardRectTransform[fromIndex];
        Transform toSquare = boardRectTransform[toIndex];

        fromHighlightInstance = Instantiate(highlightPrefab.gameObject, fromSquare);
        toHighlightInstance = Instantiate(highlightPrefab.gameObject, toSquare);

        // Reset rect transform to fill the parent square completely
        RectTransform rectFrom = fromHighlightInstance.GetComponent<RectTransform>();
        RectTransform rectTo = toHighlightInstance.GetComponent<RectTransform>();

        rectFrom.anchoredPosition = Vector2.zero;
        rectTo.anchoredPosition = Vector2.zero;
    }

    private void SpawnPiece(PieceType type, PieceColor color, int squareIndex)
    {
        if (squareIndex < 0 || squareIndex >= boardRectTransform.Length) return;

        GameObject newPieceObj = Instantiate(chessPiecePrefab, boardRectTransform[squareIndex]);
        Image img = newPieceObj.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = GetPieceSprite(type, color);
        }

        ChessPiece piece = new ChessPiece
        {
            Type = type,
            Color = color,
            PieceObject = newPieceObj,
            SquareIndex = squareIndex,
            HasMoved = false
        };

        board[squareIndex] = piece;
    }

    private Sprite GetPieceSprite(PieceType type, PieceColor color)
    {
        if (color == PieceColor.White)
        {
            return type switch
            {
                PieceType.Pawn => whitePawnSprite,
                PieceType.Rook => whiteRookSprite,
                PieceType.Knight => whiteKnightSprite,
                PieceType.Bishop => whiteBishopSprite,
                PieceType.Queen => whiteQueenSprite,
                PieceType.King => whiteKingSprite,
                _ => null
            };
        }
        else
        {
            return type switch
            {
                PieceType.Pawn => blackPawnSprite,
                PieceType.Rook => blackRookSprite,
                PieceType.Knight => blackKnightSprite,
                PieceType.Bishop => blackBishopSprite,
                PieceType.Queen => blackQueenSprite,
                PieceType.King => blackKingSprite,
                _ => null
            };
        }
    }
    #endregion
    #region IChatReceiver Implementation
    public void OnChatReceived(string userId, string message)
    {
        // 1. Ignore if it's Black's turn or system is busy moving pieces or game over
        if (!isWhiteTurn || isProcessingTurn) return;
        if (gameOver) return;

        string cleanMove = message.Trim();

        // 2. Parse move coordinates (e.g. "e2e4" or short notation "e4")
        if (TryParseMove(message, PieceColor.White, out int fromSquare, out int toSquare, out PieceType? promotion))
        {
            // 3. Validate move legality
            if (IsValidMove(fromSquare, toSquare, PieceColor.White))
            {
                // LEGAL MOVE: set processing flags and handle move with evaluation (async)
                isProcessingTurn = true;
                isWhiteTurn = false;
                HandlePlayerMoveWithEval(userId, cleanMove, fromSquare, toSquare, promotion);
            }
            else
            {
                // ILLEGAL MOVE
                ApplyPenalty(userId, cleanMove);
            }
        }
    }

    private void ApplyPenalty(string userId, string attemptedMove)
    {
        if (!leaderboard.ContainsKey(userId))
            leaderboard[userId] = new UserStats { Username = userId, Score = 0 };

        var user = leaderboard[userId];
        user.IllegalAttempts++;

        UnityEngine.Debug.Log($"[PENALTY] {userId} tried illegal move '{attemptedMove}'! ({illegalMovePenalty} pts)");
        playersMoveTMP.text = $"{userId} played {attemptedMove} (illegal)";
        // Use AwardScore so local and global leaderboards stay in sync
        AwardScore(userId, illegalMovePenalty);
    }

    private void AwardScore(string userId, int amount)
    {
        if (!leaderboard.ContainsKey(userId))
            leaderboard[userId] = new UserStats { Username = userId, Score = 0 };

        leaderboard[userId].Score += amount;
        // Also update the shared leaderboard UI
        if (LeaderboardManager.Instance != null)
            LeaderboardManager.Instance.AddScore(userId, amount);
    }

    private void SetPlayerMoveMessage(string userId, string cleanMove, int reward, string label = null)
    {
        string rewardStr = reward >= 0 ? $"+{reward}" : reward.ToString();
        if (!string.IsNullOrEmpty(lastSpecialMessage))
        {
            playersMoveTMP.text = lastSpecialMessage + (label != null ? $" ({label}, {rewardStr} points)" : $" ({rewardStr} points)");
            UnityEngine.Debug.Log(lastSpecialMessage + (label != null ? $" ({label}, {rewardStr} points)" : $" ({rewardStr} points)"));
        }
        else
        {
            playersMoveTMP.text = $"{userId} played {cleanMove} ({rewardStr} points)" + (label != null ? $" ({label})" : "");
            UnityEngine.Debug.Log($"{userId} played {cleanMove} ({rewardStr} points)" + (label != null ? $" ({label})" : ""));
        }
    }
    #endregion
    #region Move Execution & Validation
    private void ExecuteMoveOnBoard(int from, int to, PieceType? promotion = null)
    {
        ChessPiece movingPiece = board[from];
        ChessPiece targetPiece = board[to];

        // Update move highlights
        UpdateMoveHighlights(from, to);

        // Pre-move state for special detections
        lastSpecialMessage = null;
        int fromRank = from / 8;
        int toRank = to / 8;
        PieceType originalType = movingPiece.Type;

        // Handle en-passant capture: if moving pawn moves to the en-passant target square and
        // the en-passant is available for this color, remove the pawn that performed the double-step
        if (originalType == PieceType.Pawn && enPassantTarget.HasValue && to == enPassantTarget.Value &&
            enPassantAvailableFor == movingPiece.Color)
        {
            int capturedSquare = enPassantTarget.Value + (movingPiece.Color == PieceColor.Black ? 8 : -8);
            if (capturedSquare >= 0 && capturedSquare < 64 && board[capturedSquare] != null && board[capturedSquare].Type == PieceType.Pawn)
            {
                var cap = board[capturedSquare];
                if (cap.PieceObject != null) Destroy(cap.PieceObject);
                board[capturedSquare] = null;
                // indicate capture happened
                lastSpecialMessage = $"En-passant capture on {IndexToSquareName(capturedSquare)}";
                if (playersMoveTMP != null) playersMoveTMP.text = lastSpecialMessage;
            }
        }

        // Handle normal capture (target square occupant)
        if (targetPiece != null && targetPiece.PieceObject != null)
        {
            Destroy(targetPiece.PieceObject);
        }

        int fromFile = from % 8;
        int toFile = to % 8;
        int dx = toFile - fromFile;

        // Handle castling (king moves two squares horizontally)
        if (movingPiece.Type == PieceType.King && Mathf.Abs(dx) == 2)
        {
            // move king
            movingPiece.PieceObject.transform.SetParent(boardRectTransform[to], false);
            movingPiece.PieceObject.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            movingPiece.SquareIndex = to;
            movingPiece.HasMoved = true;

            // move rook accordingly
            int rookFrom = dx > 0 ? from + 3 : from - 4;
            int rookTo = dx > 0 ? from + 1 : from - 1;
            ChessPiece rook = board[rookFrom];
            if (rook != null)
            {
                if (rook.PieceObject != null)
                {
                    rook.PieceObject.transform.SetParent(boardRectTransform[rookTo], false);
                    rook.PieceObject.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                }
                rook.SquareIndex = rookTo;
                rook.HasMoved = true;
                board[rookTo] = rook;
                board[rookFrom] = null;
            }

            board[to] = movingPiece;
            board[from] = null;
            return;
        }

        // Handle capture
        if (targetPiece != null && targetPiece.PieceObject != null)
        {
            Destroy(targetPiece.PieceObject);
        }

        // Re-parent UI GameObject to new square
        movingPiece.PieceObject.transform.SetParent(boardRectTransform[to], false);
        movingPiece.PieceObject.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        movingPiece.SquareIndex = to;
        movingPiece.HasMoved = true;

        board[to] = movingPiece;
        board[from] = null;

        // Handle pawn double-step -> en-passant opportunity for the opponent BUT only if opponent has an adjacent pawn that can capture
        if (originalType == PieceType.Pawn && Mathf.Abs(toRank - fromRank) == 2)
        {
            int intermediate = (from + to) / 2;
            PieceColor opp = (movingPiece.Color == PieceColor.White) ? PieceColor.Black : PieceColor.White;
            bool opponentHasAdjacentPawn = false;
            // check adjacent files on the landing rank for opponent pawns
            int leftFile = toFile - 1;
            int rightFile = toFile + 1;
            if (leftFile >= 0)
            {
                int idx = toRank * 8 + leftFile;
                if (board[idx] != null && board[idx].Type == PieceType.Pawn && board[idx].Color == opp)
                    opponentHasAdjacentPawn = true;
            }
            if (!opponentHasAdjacentPawn && rightFile < 8)
            {
                int idx = toRank * 8 + rightFile;
                if (board[idx] != null && board[idx].Type == PieceType.Pawn && board[idx].Color == opp)
                    opponentHasAdjacentPawn = true;
            }

            if (opponentHasAdjacentPawn)
            {
                enPassantTarget = intermediate;
                enPassantAvailableFor = opp;
                if (playersMoveTMP != null)
                {
                    lastSpecialMessage = $"En-passant available on {IndexToSquareName(enPassantTarget.Value)} for {enPassantAvailableFor}";
                    playersMoveTMP.text = lastSpecialMessage;
                }
            }
            else
            {
                enPassantTarget = null;
                enPassantAvailableFor = null;
            }
        }

        // Handle pawn promotion
        if (originalType == PieceType.Pawn && (toRank == 7 || toRank == 0))
        {
            PieceType promoteTo = promotion ?? PieceType.Queen;
            movingPiece.Type = promoteTo;
            // Update sprite
            var img = movingPiece.PieceObject.GetComponent<Image>();
            if (img != null) img.sprite = GetPieceSprite(promoteTo, movingPiece.Color);
            if (playersMoveTMP != null)
            {
                lastSpecialMessage = $"Pawn promoted to {promoteTo}";
                playersMoveTMP.text = lastSpecialMessage;
            }
        }

        // After this move, if the side that could capture en-passant has just moved, the opportunity expires
        if (enPassantAvailableFor != null && movingPiece != null && movingPiece.Color == enPassantAvailableFor)
        {
            enPassantAvailableFor = null;
            enPassantTarget = null;
        }
    }

    private bool IsValidMove(int from, int to, PieceColor color)
    {
        if (from < 0 || from >= 64 || to < 0 || to >= 64) return false;

        ChessPiece piece = board[from];
        if (piece == null || piece.Color != color) return false;

        ChessPiece target = board[to];
        if (target != null && target.Color == color) return false; // Can't capture own piece
        int fromFile = from % 8;
        int fromRank = from / 8;
        int toFile = to % 8;
        int toRank = to / 8;

        int dx = toFile - fromFile;
        int dy = toRank - fromRank;

        switch (piece.Type)
        {
            case PieceType.Pawn:
                {
                    int forward = (piece.Color == PieceColor.White) ? 1 : -1;
                    // Move straight
                    if (dx == 0)
                    {
                        // Single step
                        if (dy == forward)
                        {
                            return board[to] == null;
                        }

                        // Double step from starting rank
                        int startRank = (piece.Color == PieceColor.White) ? 1 : 6;
                        if (fromRank == startRank && dy == 2 * forward)
                        {
                            int intermediate = (fromRank + forward) * 8 + fromFile;
                            return board[intermediate] == null && board[to] == null;
                        }
                    }

                    // Capture diagonally
                    if (Mathf.Abs(dx) == 1 && dy == forward)
                    {
                        return board[to] != null && board[to].Color != piece.Color;
                    }

                    return false;
                }
            case PieceType.Knight:
                {
                    int adx = Mathf.Abs(dx);
                    int ady = Mathf.Abs(dy);
                    return (adx == 1 && ady == 2) || (adx == 2 && ady == 1);
                }
            case PieceType.Bishop:
                {
                    if (Mathf.Abs(dx) != Mathf.Abs(dy)) return false;
                    int stepX = dx > 0 ? 1 : -1;
                    int stepY = dy > 0 ? 1 : -1;
                    int steps = Mathf.Abs(dx);
                    for (int i = 1; i < steps; i++)
                    {
                        int idx = (fromRank + i * stepY) * 8 + (fromFile + i * stepX);
                        if (board[idx] != null) return false;
                    }
                    return true;
                }
            case PieceType.Rook:
                {
                    if (dx != 0 && dy != 0) return false;
                    int stepX = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                    int stepY = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                    int steps = Math.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                    for (int i = 1; i < steps; i++)
                    {
                        int idx = (fromRank + i * stepY) * 8 + (fromFile + i * stepX);
                        if (board[idx] != null) return false;
                    }
                    return true;
                }
            case PieceType.Queen:
                {
                    // Combine rook and bishop
                    if (dx == 0 || dy == 0)
                    {
                        int stepX = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                        int stepY = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                        int steps = Math.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                        for (int i = 1; i < steps; i++)
                        {
                            int idx = (fromRank + i * stepY) * 8 + (fromFile + i * stepX);
                            if (board[idx] != null) return false;
                        }
                        return true;
                    }
                    else if (Mathf.Abs(dx) == Mathf.Abs(dy))
                    {
                        int stepX = dx > 0 ? 1 : -1;
                        int stepY = dy > 0 ? 1 : -1;
                        int steps = Mathf.Abs(dx);
                        for (int i = 1; i < steps; i++)
                        {
                            int idx = (fromRank + i * stepY) * 8 + (fromFile + i * stepX);
                            if (board[idx] != null) return false;
                        }
                        return true;
                    }
                    return false;
                }
            case PieceType.King:
                {
                    if (Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 1)
                        return true;

                    // Castling
                    if (Mathf.Abs(dx) == 2 && dy == 0 && !piece.HasMoved)
                    {
                        int rookFrom = dx > 0 ? from + 3 : from - 4;
                        if (rookFrom < 0 || rookFrom >= 64) return false;
                        ChessPiece rook = board[rookFrom];
                        if (rook == null || rook.Type != PieceType.Rook || rook.Color != piece.Color || rook.HasMoved) return false;

                        // squares between king and rook must be empty
                        int start = Math.Min(from, rookFrom) + 1;
                        int end = Math.Max(from, rookFrom) - 1;
                        for (int i = start; i <= end; i++)
                        {
                            if (board[i] != null) return false;
                        }

                        // king must not be in check, and squares it passes through must not be attacked
                        if (IsKingInCheck(piece.Color)) return false;
                        int step = dx > 0 ? 1 : -1;
                        int pass1 = from + step; // square king passes through
                        int dest = to;
                        PieceColor opponent = (piece.Color == PieceColor.White) ? PieceColor.Black : PieceColor.White;
                        if (IsSquareAttackedBy(pass1, opponent)) return false;
                        if (IsSquareAttackedBy(dest, opponent)) return false;

                        return true;
                    }

                    return false;
                }
            default:
                return false;
        }
    }

    private bool TryParseMove(string input, PieceColor color, out int fromSquare, out int toSquare, out PieceType? promotion)
    {
        fromSquare = -1;
        toSquare = -1;
        promotion = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        string orig = input.Trim();
        // Remove common annotations like +, # and capture markers 'x'
        string cleaned = Regex.Replace(orig, @"[+#!]", "").Trim();

        // Normalize separators: 'to', '-', '->', spaces between squares
        cleaned = Regex.Replace(cleaned, "(?i)\\bto\\b", ""); // remove word 'to'
        cleaned = cleaned.Replace("->", "");
        cleaned = cleaned.Replace("-", "");
        cleaned = cleaned.Replace(" ", "");

        // Handle castling notation (O-O, O-O-O, 0-0)
        string castleStr = Regex.Replace(orig.ToLower(), "[^o0]", "");
        if (castleStr == "oo" || castleStr == "00")
        {
            int kingIdx = FindKingIndex(color);
            if (kingIdx >= 0)
            {
                fromSquare = kingIdx;
                string dest = color == PieceColor.White ? "g1" : "g8";
                toSquare = SquareNameToIndex(dest);
                return true;
            }
        }
        if (castleStr == "ooo" || castleStr == "000")
        {
            int kingIdx = FindKingIndex(color);
            if (kingIdx >= 0)
            {
                fromSquare = kingIdx;
                string dest = color == PieceColor.White ? "c1" : "c8";
                toSquare = SquareNameToIndex(dest);
                return true;
            }
        }

        // If now matches long notation (e2e4) possibly with promotion e7e8q or e7e8=q
        if (Regex.IsMatch(cleaned, "^[a-h][1-8][a-h][1-8][qrbnQRBN]?$", RegexOptions.IgnoreCase))
        {
            string a = cleaned.Substring(0, 2);
            string b = cleaned.Substring(2, 2);
            fromSquare = SquareNameToIndex(a);
            toSquare = SquareNameToIndex(b);
            if (cleaned.Length == 5)
            {
                char p = char.ToLower(cleaned[4]);
                promotion = p switch { 'q' => PieceType.Queen, 'r' => PieceType.Rook, 'b' => PieceType.Bishop, 'n' => PieceType.Knight, _ => null };
            }
            return true;
        }

        // Handle piece-letter algebraic like 'Ne3' or 'Qe6' (single destination)
        if (Regex.IsMatch(cleaned, "^[KQRBNkqrbn][a-h][1-8]$"))
        {
            char pieceChar = char.ToUpper(cleaned[0]);
            string dest = cleaned.Substring(1, 2);
            toSquare = SquareNameToIndex(dest);
            PieceType desired = pieceChar switch
            {
                'K' => PieceType.King,
                'Q' => PieceType.Queen,
                'R' => PieceType.Rook,
                'B' => PieceType.Bishop,
                'N' => PieceType.Knight,
                _ => PieceType.Pawn
            };

            if (TryFindSourceForPiece(desired, color, toSquare, out fromSquare))
                return true;
        }

        // Handle full-name piece moves like 'queen e4' or 'queen to e4' (we removed 'to' and spaces above)
        var mFull = Regex.Match(orig.Trim(), "(?i)^(king|queen|rook|bishop|knight|pawn)\\s*(?:to)?\\s*([a-h][1-8])$");
        if (mFull.Success)
        {
            string pieceName = mFull.Groups[1].Value.ToLower();
            string dest = mFull.Groups[2].Value.ToLower();
            toSquare = SquareNameToIndex(dest);
            PieceType desired = pieceName switch
            {
                "king" => PieceType.King,
                "queen" => PieceType.Queen,
                "rook" => PieceType.Rook,
                "bishop" => PieceType.Bishop,
                "knight" => PieceType.Knight,
                "pawn" => PieceType.Pawn,
                _ => PieceType.Pawn
            };

            if (TryFindSourceForPiece(desired, color, toSquare, out fromSquare))
                return true;
        }

        // Handle simple destination only for pawns (e4) possibly with promotion like e8=Q or e8Q
        var mPawnProm = Regex.Match(orig.Trim(), "(?i)^([a-h][1-8])(?:=)?(q|r|b|n|queen|rook|bishop|knight)?$");
        if (mPawnProm.Success)
        {
            string destStr = mPawnProm.Groups[1].Value.ToLower();
            toSquare = SquareNameToIndex(destStr);
            if (mPawnProm.Groups.Count > 1 && mPawnProm.Groups[2].Success)
            {
                string p = mPawnProm.Groups[2].Value.ToLower();
                if (p.Length == 1)
                {
                    promotion = p switch { "q" => PieceType.Queen, "r" => PieceType.Rook, "b" => PieceType.Bishop, "n" => PieceType.Knight, _ => (PieceType?)null };
                }
                else
                {
                    promotion = p switch { "queen" => PieceType.Queen, "rook" => PieceType.Rook, "bishop" => PieceType.Bishop, "knight" => PieceType.Knight, _ => (PieceType?)null };
                }
            }
            int targetFile = toSquare % 8;
            int targetRank = toSquare / 8;

            // Search for pawn source(s)
            int direction = (color == PieceColor.White) ? -1 : 1; // note: board rank 0 is rank1
            int sourceRank = targetRank + direction;
            int candidateIndex = sourceRank * 8 + targetFile;

            if (candidateIndex >= 0 && candidateIndex < 64 && board[candidateIndex] != null &&
                board[candidateIndex].Type == PieceType.Pawn && board[candidateIndex].Color == color)
            {
                fromSquare = candidateIndex;
                return true;
            }

            // Also consider double-step pawn from starting rank
            int startRank = (color == PieceColor.White) ? 1 : 6;
            int candidateDouble = startRank * 8 + targetFile;
            if (candidateDouble >= 0 && candidateDouble < 64 && board[candidateDouble] != null &&
                board[candidateDouble].Type == PieceType.Pawn && board[candidateDouble].Color == color)
            {
                // ensure path clear
                int intermediate = (startRank + ((color == PieceColor.White) ? 1 : -1)) * 8 + targetFile;
                if (board[intermediate] == null && board[toSquare] == null)
                {
                    fromSquare = candidateDouble;
                    return true;
                }
            }
        }

        return false;
    }

    // Try to find a source square for a given piece type that can move to 'toSquare'
    private bool TryFindSourceForPiece(PieceType desired, PieceColor color, int toSquare, out int fromSquare)
    {
        fromSquare = -1;
        List<int> candidates = new List<int>();
        for (int i = 0; i < 64; i++)
        {
            var p = board[i];
            if (p == null) continue;
            if (p.Color != color) continue;
            if (p.Type != desired) continue;
            if (IsValidMove(i, toSquare, color)) candidates.Add(i);
        }

        if (candidates.Count == 0) return false;

        // Prefer a move that doesn't leave king in check
        foreach (int cand in candidates)
        {
            var snap = SimulateMove(cand, toSquare);
            bool inCheck = IsKingInCheck(color);
            UndoSimulateMove(snap);
            if (!inCheck)
            {
                fromSquare = cand;
                return true;
            }
        }

        // fallback to first candidate
        fromSquare = candidates[0];
        return true;
    }

    private int SquareNameToIndex(string name) // e.g. "a1" -> 0, "h8" -> 63
    {
        int file = name[0] - 'a'; // 0..7
        int rank = name[1] - '1'; // 0..7
        return rank * 8 + file;
    }

    private string IndexToSquareName(int index)
    {
        int file = index % 8;
        int rank = index / 8;
        return $"{(char)('a' + file)}{rank + 1}";
    }

    private string GenerateBoardFEN()
    {
        // Builds a FEN string based on current internal board state
        string fen = "";
        for (int rank = 7; rank >= 0; rank--)
        {
            int emptyCount = 0;
            for (int file = 0; file < 8; file++)
            {
                int idx = rank * 8 + file;
                ChessPiece piece = board[idx];

                if (piece == null)
                {
                    emptyCount++;
                }
                else
                {
                    if (emptyCount > 0)
                    {
                        fen += emptyCount;
                        emptyCount = 0;
                    }
                    char letter = GetPieceChar(piece.Type);
                    fen += (piece.Color == PieceColor.White) ? char.ToUpper(letter) : char.ToLower(letter);
                }
            }
            if (emptyCount > 0) fen += emptyCount;
            if (rank > 0) fen += "/";
        }

        string activeColor = isWhiteTurn ? "w" : "b";
        return $"{fen} {activeColor} KQkq - 0 1";
    }

    private char GetPieceChar(PieceType type) => type switch
    {
        PieceType.Pawn => 'p',
        PieceType.Knight => 'n',
        PieceType.Bishop => 'b',
        PieceType.Rook => 'r',
        PieceType.Queen => 'q',
        PieceType.King => 'k',
        _ => 'p'
    };

    // ------------------------
    // Check & Checkmate helpers
    // ------------------------
    private int FindKingIndex(PieceColor color)
    {
        for (int i = 0; i < 64; i++)
        {
            var p = board[i];
            if (p != null && p.Type == PieceType.King && p.Color == color)
                return i;
        }
        return -1;
    }
    private bool IsSquareAttackedBy(int squareIndex, PieceColor attackerColor)
    {
        int sqFile = squareIndex % 8;
        int sqRank = squareIndex / 8;

        for (int i = 0; i < 64; i++)
        {
            var p = board[i];
            if (p == null || p.Color != attackerColor) continue;

            int fromFile = i % 8;
            int fromRank = i / 8;
            int dx = sqFile - fromFile;
            int dy = sqRank - fromRank;

            switch (p.Type)
            {
                case PieceType.Pawn:
                    {
                        int forward = (p.Color == PieceColor.White) ? 1 : -1;
                        if (dy == forward && Math.Abs(dx) == 1) return true;
                        break;
                    }
                case PieceType.Knight:
                    {
                        int adx = Math.Abs(dx);
                        int ady = Math.Abs(dy);
                        if ((adx == 1 && ady == 2) || (adx == 2 && ady == 1)) return true;
                        break;
                    }
                case PieceType.Bishop:
                    {
                        if (Math.Abs(dx) != Math.Abs(dy)) break;
                        int stepX = dx > 0 ? 1 : -1;
                        int stepY = dy > 0 ? 1 : -1;
                        int steps = Math.Abs(dx);
                        bool blocked = false;
                        for (int s = 1; s < steps; s++)
                        {
                            int idx = (fromRank + s * stepY) * 8 + (fromFile + s * stepX);
                            if (board[idx] != null) { blocked = true; break; }
                        }
                        if (!blocked) return true;
                        break;
                    }
                case PieceType.Rook:
                    {
                        if (dx != 0 && dy != 0) break;
                        int stepX = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                        int stepY = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                        int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
                        bool blocked = false;
                        for (int s = 1; s < steps; s++)
                        {
                            int idx = (fromRank + s * stepY) * 8 + (fromFile + s * stepX);
                            if (board[idx] != null) { blocked = true; break; }
                        }
                        if (!blocked) return true;
                        break;
                    }
                case PieceType.Queen:
                    {
                        if (dx == 0 || dy == 0)
                        {
                            int stepX = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                            int stepY = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
                            bool blocked = false;
                            for (int s = 1; s < steps; s++)
                            {
                                int idx = (fromRank + s * stepY) * 8 + (fromFile + s * stepX);
                                if (board[idx] != null) { blocked = true; break; }
                            }
                            if (!blocked) return true;
                        }
                        else if (Math.Abs(dx) == Math.Abs(dy))
                        {
                            int stepX = dx > 0 ? 1 : -1;
                            int stepY = dy > 0 ? 1 : -1;
                            int steps = Math.Abs(dx);
                            bool blocked = false;
                            for (int s = 1; s < steps; s++)
                            {
                                int idx = (fromRank + s * stepY) * 8 + (fromFile + s * stepX);
                                if (board[idx] != null) { blocked = true; break; }
                            }
                            if (!blocked) return true;
                        }
                        break;
                    }
                case PieceType.King:
                    {
                        if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) return true;
                        break;
                    }
            }
        }

        return false;
    }
    private bool IsKingInCheck(PieceColor color)
    {
        int kingIdx = FindKingIndex(color);
        if (kingIdx == -1) return false;
        PieceColor attacker = (color == PieceColor.White) ? PieceColor.Black : PieceColor.White;
        return IsSquareAttackedBy(kingIdx, attacker);
    }
    private class MoveSnapshot
    {
        public int From;
        public int To;
        public ChessPiece Moved;
        public ChessPiece Captured;
        public bool Promoted;
        public PieceType OriginalType;
        public int RookFrom = -1;
        public int RookTo = -1;
        public ChessPiece RookMoved;
        public ChessPiece RookCaptured;
    }

    private MoveSnapshot SimulateMove(int from, int to, PieceType? promotion = null)
    {
        var snap = new MoveSnapshot { From = from, To = to };
        snap.Moved = board[from];
        snap.Captured = board[to];

        if (snap.Moved == null)
            return snap;

        int fromFile = from % 8;
        int toFile = to % 8;
        int dx = toFile - fromFile;
        int toRank = to / 8;

        // handle castling (king moves two squares)
        if (snap.Moved.Type == PieceType.King && Mathf.Abs(dx) == 2)
        {
            int rookFrom = dx > 0 ? from + 3 : from - 4;
            int rookTo = dx > 0 ? from + 1 : from - 1;
            snap.RookFrom = rookFrom;
            snap.RookTo = rookTo;
            snap.RookMoved = board[rookFrom];
            snap.RookCaptured = board[rookTo];

            // move king
            board[to] = snap.Moved;
            board[from] = null;
            snap.Moved.SquareIndex = to;

            // move rook
            if (snap.RookMoved != null)
            {
                board[rookTo] = snap.RookMoved;
                board[rookFrom] = null;
                snap.RookMoved.SquareIndex = rookTo;
            }

            return snap;
        }

        // Normal move
        board[to] = snap.Moved;
        board[from] = null;
        snap.Moved.SquareIndex = to;

        // handle promotion (simulate as queen if promotion requested or if destination is last rank)
        if (snap.Moved.Type == PieceType.Pawn && (toRank == 7 || toRank == 0))
        {
            snap.Promoted = true;
            snap.OriginalType = snap.Moved.Type;
            snap.Moved.Type = promotion ?? PieceType.Queen;
        }

        return snap;
    }

    private void UndoSimulateMove(MoveSnapshot snap)
    {
        if (snap == null) return;

        // restore rook if castling
        if (snap.RookFrom != -1)
        {
            // move king back
            board[snap.From] = snap.Moved;
            board[snap.To] = snap.Captured;
            if (snap.Moved != null) snap.Moved.SquareIndex = snap.From;

            // restore rook
            if (snap.RookMoved != null)
            {
                board[snap.RookFrom] = snap.RookMoved;
                board[snap.RookTo] = snap.RookCaptured;
                snap.RookMoved.SquareIndex = snap.RookFrom;
            }

            return;
        }

        // normal restore
        board[snap.From] = snap.Moved;
        board[snap.To] = snap.Captured;
        if (snap.Moved != null)
        {
            snap.Moved.SquareIndex = snap.From;
            if (snap.Promoted)
            {
                snap.Moved.Type = snap.OriginalType;
            }
        }
    }
    private bool HasAnyLegalMove(PieceColor color)
    {
        for (int from = 0; from < 64; from++)
        {
            var p = board[from];
            if (p == null || p.Color != color) continue;

            for (int to = 0; to < 64; to++)
            {
                if (!IsValidMove(from, to, color)) continue;

                var snap = SimulateMove(from, to);
                bool kingInCheck = IsKingInCheck(color);
                UndoSimulateMove(snap);

                if (!kingInCheck) return true;
            }
        }
        return false;
    }
    #endregion
    #region Stockfish AI Bot Integration
    private void InitStockfish()
    {
        try
        {
            string fullPath = System.IO.Path.Combine(Application.dataPath, stockfishPath);
            stockfishProcess = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fullPath,
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                }
            };

            stockfishProcess.OutputDataReceived += (sender, args) =>
            {
                if (string.IsNullOrEmpty(args.Data)) return;

                // Parse 'info' score lines for evaluation callbacks
                if (args.Data.StartsWith("info"))
                {
                    // Example: info depth 20 score cp 34 ...
                    try
                    {
                        var mCp = Regex.Match(args.Data, @"score cp (-?\d+)");
                        if (mCp.Success)
                        {
                            int val = int.Parse(mCp.Groups[1].Value);
                            lock (evalLock) { currentEvalScore = val; }
                        }
                        var mMate = Regex.Match(args.Data, @"score mate (-?\d+)");
                        if (mMate.Success)
                        {
                            int mate = int.Parse(mMate.Groups[1].Value);
                            // represent mate as very large cp sign-aware
                            int val = mate > 0 ? 100000 - mate : -100000 - mate;
                            lock (evalLock) { currentEvalScore = val; }
                        }
                    }
                    catch { }
                }

                if (args.Data.StartsWith("bestmove"))
                {
                    string bestMove = args.Data.Split(' ')[1]; // e.g., "e7e5"

                    // If an evaluation request is pending, deliver eval result instead of treating as a bot move
                    bool handledByEval = false;
                    lock (evalLock)
                    {
                        if (pendingEvalCallback != null)
                        {
                            int? score = currentEvalScore;
                            string bm = bestMove;
                            Action<int?, string> cb = pendingEvalCallback;
                            // enqueue callback on main thread
                            lock (mainThreadActions)
                            {
                                mainThreadActions.Enqueue(() =>
                                {
                                    try
                                    {
                                        cb?.Invoke(score, bm);
                                    }
                                    catch (Exception ex)
                                    {
                                        UnityEngine.Debug.LogError($"Error in eval callback: {ex}");
                                    }
                                });
                            }
                            // clear pending eval state
                            pendingEvalCallback = null;
                            currentEvalScore = null;
                            //currentEvalBestMove = null;
                            handledByEval = true;
                        }
                    }

                    if (!handledByEval)
                    {
                        // Dispatch execution back to main thread
                        lock (mainThreadActions)
                        {
                            mainThreadActions.Enqueue(() =>
                            {
                                try
                                {
                                    OnBotMoveReceived(bestMove);
                                }
                                catch (Exception ex)
                                {
                                    UnityEngine.Debug.LogError($"Error handling bot move: {ex}");
                                }
                            });
                        }
                    }
                }
            };

            stockfishProcess.Start();
            stockfishProcess.BeginOutputReadLine();

            // Set UCI options
            stockfishProcess.StandardInput.WriteLine("uci");
            stockfishProcess.StandardInput.WriteLine($"setoption name Skill Level value {botSkillLevel}");
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogError($"Failed to initialize Stockfish: {ex.Message}");
        }
    }

    private IEnumerator TriggerBotTurnRoutine()
    {
        yield return new WaitForSeconds(botMoveDelay);

        string currentFEN = GenerateBoardFEN();
        stockfishProcess.StandardInput.WriteLine($"position fen {currentFEN}");
        stockfishProcess.StandardInput.WriteLine("go movetime 1000"); // 1 second search
    }

    // Request an evaluation of the current board position from Stockfish.
    // Calls callback(scoreInCentipawns, bestMove) on the main thread when ready.
    private bool RequestStockfishEvaluation(Action<int?, string> callback, int movetime = 250)
    {
        if (stockfishProcess == null || stockfishProcess.HasExited || callback == null) return false;
        lock (evalLock)
        {
            if (pendingEvalCallback != null) return false; // already one pending
            pendingEvalCallback = callback;
            currentEvalScore = null;
            //currentEvalBestMove = null;
        }

        string fen = GenerateBoardFEN();
        try
        {
            stockfishProcess.StandardInput.WriteLine($"position fen {fen}");
            stockfishProcess.StandardInput.WriteLine($"go movetime {movetime}");
            return true;
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogError($"Failed to send eval to Stockfish: {ex}");
            lock (evalLock) { pendingEvalCallback = null; }
            return false;
        }
    }
    // Compute material balance (white material - black material) using piece values
    private int ComputeMaterialBalance()
    {
        int score = 0;
        for (int i = 0; i < 64; i++)
        {
            var p = board[i];
            if (p == null) continue;
            int val = p.Type switch
            {
                PieceType.Pawn => 1,
                PieceType.Knight => 3,
                PieceType.Bishop => 3,
                PieceType.Rook => 5,
                PieceType.Queen => 9,
                PieceType.King => 0,
                _ => 0
            };
            score += (p.Color == PieceColor.White) ? val : -val;
        }
        return score;
    }

    private void UpdateCPLossMeter(int? swing)
    {
        if (cpSlider == null) return;

        // If no evaluation, set neutral position (center) and clear label
        if (!swing.HasValue)
        {
            cpSlider.value = 0.5f;
            if (cpLabel != null) cpLabel.text = string.Empty;
            return;
        }

        // swing: positive = better for White, negative = better for Black
        int s = swing.Value;
        // Map swing to slider centered at 0.5: swing == +cpMax -> 1.0, swing == -cpMax -> 0.0
        float normalized = cpMax > 0 ? Mathf.Clamp((float)s / (float)cpMax / 2f, -0.5f, 0.5f) : 0f;
        float t = 0.5f + normalized;

        // Animate slider to new value
        cpSlider.DOKill();
        cpSlider.DOValue(t, cpAnimDuration).SetEase(Ease.OutCubic);

        if (cpLabel != null)
        {
            if (s == 0) cpLabel.text = "Even";
            else if (s > 0) cpLabel.text = $"Black +{s} cp";
            else cpLabel.text = $"White +{Math.Abs(s)} cp";
        }
    }

    private void HandlePlayerMoveWithEval(string userId, string cleanMove, int fromSquare, int toSquare, PieceType? promotion)
    {
        // If we cannot contact Stockfish or an eval is already in progress, fall back to immediate processing
        if (stockfishProcess == null || stockfishProcess.HasExited || evalInProgress == true)
        {
            ExecuteMoveOnBoard(fromSquare, toSquare, promotion);
            int reward = 50;
            SetPlayerMoveMessage(userId, cleanMove, reward, null);
            AwardScore(userId, reward);
            StartCoroutine(TriggerBotTurnRoutine());
            return;
        }

        // Step 1: get pre-move evaluation (score, bestmove)
        bool requested = RequestStockfishEvaluation((preScore, preBestMove) =>
        {
            // Run on main thread
            // Compute material balance before executing the visual move
            int preMaterial = ComputeMaterialBalance();

            // Execute the player's move on visual board
            ExecuteMoveOnBoard(fromSquare, toSquare, promotion);

            // Step 2: get post-move evaluation
            bool requested2 = RequestStockfishEvaluation((postScore, postBestMove) =>
            {
                // Compute swing from white perspective (centipawn eval)
                int pre = preScore ?? 0;
                int post = postScore ?? 0;
                int swing = post - pre; // swing from Black's perspective (positive = better for Black)
                int whiteSwing = -swing; // swing from White's perspective (positive = better for White)

                // Update centipawn loss meter
                UpdateCPLossMeter(swing);

                // Compute material swing (simple piece values) after the move
                int postMaterial = ComputeMaterialBalance();
                int materialSwing = postMaterial - preMaterial; // positive = white gained material

                // Determine move label
                string label = "good move"; // default fallback

                // Build player's UCI string to compare against engine's bestmove
                string playerUci = IndexToSquareName(fromSquare) + IndexToSquareName(toSquare);
                if (promotion != null)
                    playerUci += char.ToLower(GetPieceChar(promotion.Value));

                bool isBestMove = !string.IsNullOrEmpty(preBestMove) && string.Equals(preBestMove, playerUci, StringComparison.OrdinalIgnoreCase);

                if (isBestMove)
                {
                    label = "best move";
                }
                else if (materialSwing <= -9 || whiteSwing <= -300)
                {
                    label = "blunder";
                }
                else if (materialSwing <= -3 || whiteSwing <= -100)
                {
                    label = "mistake";
                }
                else if (whiteSwing <= -50)
                {
                    label = "inaccuracy";
                }
                else if (whiteSwing >= 100)
                {
                    label = "great move";
                }
                else if (whiteSwing >= -15)
                {
                    label = "excellent";
                }

                int reward = label switch
                {
                    "great move" => 150,
                    "best move" => 100,
                    "excellent" => 80,
                    "good move" => 50,
                    "inaccuracy" => 10,
                    "mistake" => 0,
                    "blunder" => -30,
                    _ => 50
                };
                // Prefer special message (promotion/en-passant). Append label if present
                SetPlayerMoveMessage(userId, cleanMove, reward, label);
                AwardScore(userId, reward);

                // After performing the move, check for check/checkmate etc.
                bool blackInCheck = IsKingInCheck(PieceColor.Black);
                if (blackInCheck && !HasAnyLegalMove(PieceColor.Black))
                {
                    playersMoveTMP.text = $"{userId} delivered checkmate!";
                    AwardScore(userId, 1000);
                    gameOver = true;
                    isProcessingTurn = false;
                    return;
                }

                // Trigger Stockfish Bot turn after delay
                StartCoroutine(TriggerBotTurnRoutine());
            });

            if (!requested2)
            {
                // fallback: no post-eval available
                int reward = 50;
                SetPlayerMoveMessage(userId, cleanMove, reward, null);
                AwardScore(userId, reward);
                // clear CP meter when no eval
                UpdateCPLossMeter(null);
                StartCoroutine(TriggerBotTurnRoutine());
            }
        });

        if (!requested)
        {
            // fallback immediate
            ExecuteMoveOnBoard(fromSquare, toSquare, promotion);
            int reward = 50;
            SetPlayerMoveMessage(userId, cleanMove, reward, null);
            AwardScore(userId, reward);
            // clear CP meter when no eval
            UpdateCPLossMeter(null);
            StartCoroutine(TriggerBotTurnRoutine());
        }
    }

    private void OnBotMoveReceived(string uciMove)
    {
        // Capture the pre-move evaluation (from Black's perspective) and material balance
        int preMaterial = ComputeMaterialBalance();
        int? preScore = null;
        lock (evalLock)
        {
            preScore = currentEvalScore;
        }

        if (uciMove.Length >= 4)
        {
            int fromSquare = SquareNameToIndex(uciMove.Substring(0, 2));
            int toSquare = SquareNameToIndex(uciMove.Substring(2, 2));
            PieceType? promotion = null;
            if (uciMove.Length >= 5)
            {
                char p = char.ToLower(uciMove[4]);
                promotion = p switch { 'q' => PieceType.Queen, 'r' => PieceType.Rook, 'b' => PieceType.Bishop, 'n' => PieceType.Knight, _ => (PieceType?)null };
            }

            ExecuteMoveOnBoard(fromSquare, toSquare, promotion);
            UnityEngine.Debug.Log($" [BOT MOVE] Stockfish played {uciMove}");
        }

        // Return turn state to White so the evaluation FEN is generated with White to move,
        // but keep isProcessingTurn = true so players cannot move until the evaluation completes.
        if (!gameOver)
        {
            isWhiteTurn = true;
        }

        // Request evaluation of the position after the bot's move
        bool requested = RequestStockfishEvaluation((postScore, postBestMove) =>
        {
            // Calculate swing for Black:
            // preScore is from Black's perspective, postScore is from White's perspective.
            int pre = preScore ?? 0;
            int post = postScore ?? 0;
            int swing = -post - pre;

            // Update the slider meter
            UpdateCPLossMeter(swing);

            // Compute material swing from Black's perspective (positive = White gained, negative = Black gained)
            int postMaterial = ComputeMaterialBalance();
            int materialSwing = postMaterial - preMaterial;
            int blackMaterialSwing = -materialSwing;

            // Determine bot move label
            string label = "good move"; // default fallback
            if (blackMaterialSwing <= -9 || swing <= -300)
            {
                label = "blunder";
            }
            else if (blackMaterialSwing <= -3 || swing <= -100)
            {
                label = "mistake";
            }
            else if (swing <= -50)
            {
                label = "inaccuracy";
            }
            else if (swing >= 100)
            {
                label = "great move";
            }
            else if (swing >= -15)
            {
                label = "excellent";
            }

            // Set final text for bot move
            if (string.IsNullOrEmpty(lastSpecialMessage))
            {
                playersMoveTMP.text = $"Stockfish played {uciMove} ({label})";
            }
            else
            {
                playersMoveTMP.text = lastSpecialMessage + $" ({label})";
            }

            // Return turn to TikTok Chat and check for checkmate
            if (!gameOver)
            {
                bool whiteInCheck = IsKingInCheck(PieceColor.White);
                if (whiteInCheck)
                {
                    if (!HasAnyLegalMove(PieceColor.White))
                    {
                        playersMoveTMP.text = "Stockfish delivered checkmate!";
                        AwardScore("Stockfish", 1000);
                        gameOver = true;
                        isProcessingTurn = false;
                        isWhiteTurn = false;
                        return;
                    }
                    else
                    {
                        playersMoveTMP.text = "Stockfish played and gave check.";
                    }
                }

                isProcessingTurn = false;
            }
        });

        // Fallback if the evaluation request fails
        if (!requested)
        {
            if (string.IsNullOrEmpty(lastSpecialMessage))
            {
                playersMoveTMP.text = $"Stockfish played {uciMove}";
            }
            else
            {
                playersMoveTMP.text = lastSpecialMessage;
            }

            if (!gameOver)
            {
                bool whiteInCheck = IsKingInCheck(PieceColor.White);
                if (whiteInCheck)
                {
                    if (!HasAnyLegalMove(PieceColor.White))
                    {
                        playersMoveTMP.text = "Stockfish delivered checkmate!";
                        AwardScore("Stockfish", 1000);
                        gameOver = true;
                        isProcessingTurn = false;
                        isWhiteTurn = false;
                        return;
                    }
                    else
                    {
                        playersMoveTMP.text = "Stockfish played and gave check.";
                    }
                }
                isProcessingTurn = false;
            }
        }
    }


    private void OnApplicationQuit()
    {
        if (stockfishProcess != null && !stockfishProcess.HasExited)
        {
            stockfishProcess.Kill();
            stockfishProcess.Dispose();
        }
    }
    #endregion
}