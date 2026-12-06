using System;
using System.Collections.Generic;
using System;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using UI;
using Game;
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddSingleton<IXoGame, HumanVsAI>();
var app = builder.Build();
app.Lifetime.ApplicationStarted.Register(() =>
{
    var url = app.Services.GetRequiredService<IServer>()
        .Features.Get<IServerAddressesFeature>()!.Addresses.First();

    Console.WriteLine($"Game running at {url}");

    try
    {
        System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
    }
    catch { }
});
app.MapPost("/api/start", (StartRequest request, IXoGame game) =>
{
    if (request.HumanSide != "X" && request.HumanSide != "O") return Results.BadRequest("Choose X or O.");
    game.Start(request.HumanSide);
    return Results.Ok(game.GetState());
});
app.MapPost("/api/move", (MoveRequest request, IXoGame game) =>
{
    if (request.Index < 0 || request.Index > 8) return Results.BadRequest("Invalid cell index.");
    game.MakeMove(request.Index);
    return Results.Ok(game.GetState());
});
app.MapGet("/api/state", (IXoGame game) =>
{
    return Results.Ok(game.GetState());
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.Run();
namespace UI
{
    public record StartRequest(string HumanSide);
    public record MoveRequest(int Index);
    public interface IXoGame
    {
        void Start(string humanSide);
        void MakeMove(int index);
        GameState GetState();
    }
    public class GameState
    {
        public string[] Board { get; set; } = new string[9];
        public string CurrentTurn { get; set; } = "X";
        public string Status { get; set; } = "Playing";
        public int[] WinningCells { get; set; } = [];
    }
}
namespace Game{
    using UI;
    public enum Player{
        X = 'X',
        O = 'O'
    }
    public class State{
        public char[] map { get; set; }
        public Player turn { get; set; }
        public int val { get; set; }
        public State(){
            turn = Player.X;
            map = new char[9];
            Array.Fill(map, '-');
        }
    }
    class HumanVsAI : IXoGame{
        private Player human;
        private Player ai;
        private State state = new State();
        private long nodesVisited;
        private static readonly int[][] Lines = {
            new[] {0, 1, 2}, new[] {3, 4, 5}, new[] {6, 7, 8},
            new[] {0, 3, 6}, new[] {1, 4, 7}, new[] {2, 5, 8},
            new[] {0, 4, 8}, new[] {2, 4, 6}
        };
        // static void Main(){
        //     new HumanVsAI().PlayGame();
        // }
        // New UI interface functions
        public void Start(string humanSide)
        {
            setSides(humanSide);
            state = new State();
            if (ai == Player.X) state = ComputerTurn(state);
        }
        public void MakeMove(int index)
        {
            if (IsWinner(state.map, 'X') || IsWinner(state.map, 'O') || IsDraw(state.map)) return;
            if (state.turn != human || index < 0 || index > 8 || state.map[index] != '-') return;
            state.map[index] = (char)human;
            state.turn = ai;
            state = ComputerTurn(state);
        }
        public GameState GetState()
        {
            string status = "Playing";
            if (IsWinner(state.map, (char)Player.X))status = "Winner is X";
            else if (IsWinner(state.map, (char)Player.O)) status = "Winner is O";
            else if (IsDraw(state.map)) status = "Draw.";
            int[]? winningLine = null;
            char winner = status == "Winner is X" ? (char)Player.X : status == "Winner is O" ? (char)Player.O : '\0';
            if (winner != '\0')
            {
                foreach (var line in Lines)
                {
                    if (state.map[line[0]] == winner &&
                        state.map[line[1]] == winner &&
                        state.map[line[2]] == winner)
                    {
                        winningLine = line;
                        break;
                    }
                }
            }
            return new GameState
            {
                Board = state.map.Select(c => c == '\0' ? "" : c.ToString()).ToArray(),
                CurrentTurn = state.turn.ToString(),
                Status = status,
                WinningCells = winningLine ?? []
            };
        }
        //-----------------------------------
        void setSides(string humanSide)
        {
            if (humanSide == "X") human = Player.X;
            if (humanSide == "O") human = Player.O;
            ai = OtherPlayer(human);
        }
        public void PlayGame(){
            human = AskSide();
            ai = OtherPlayer(human);
            state = new State();
            while (true){
                DisplayState(state);
                if (IsGameOver(state))
                    break;
                if (state.turn == human){
                    int move = AskMove(state);
                    state.map[move] = (char)human;
                    state.turn = ai;
                }else{
                    Console.WriteLine("Computer is thinking...");
                    nodesVisited = 0;
                    state = ComputerTurn(state);
                    Console.WriteLine($"(searched {nodesVisited} nodes)");
                }
            }
        }
        private Player AskSide(){
            while (true){
                Console.WriteLine("Pick X or O (X goes first):");
                string s = (Console.ReadLine() ?? "").Trim().ToUpper();
                if (s == "X") return Player.X;
                if (s == "O") return Player.O;
            }
        }
        private int AskMove(State s){
            while (true){
                Console.WriteLine("Enter move index (0-8):");
                if (int.TryParse(Console.ReadLine(), out int move) && move >= 0 && move < 9 && s.map[move] == '-'){
                    return move;
                }
                Console.WriteLine("Invalid move, try again.");
            }
        }
        private Player OtherPlayer(Player p){
            return p == Player.X ? Player.O : Player.X;
        }
        private bool IsWinner(char[] map, char p){
            foreach (var line in Lines){
                if (map[line[0]] == p && map[line[1]] == p && map[line[2]] == p) return true;
            }
            return false;
        }
        private bool IsDraw(char[] map){
            foreach (char c in map){
                if (c == '-') return false;
            }
            return true;
        }
        private bool IsGameOver(State s){
            if (IsWinner(s.map, (char)Player.X)){
                Console.WriteLine("Winner is X");
                return true;
            }
            if (IsWinner(s.map, (char)Player.O)){
                Console.WriteLine("Winner is O");
                return true;
            }
            if (IsDraw(s.map)){
                Console.WriteLine("Draw");
                return true;
            }
            return false;
        }
        private void DisplayState(State s){
            Console.WriteLine();
            for (int i = 0; i < s.map.Length; i++){
                Console.Write(s.map[i] == '-' ? (char)('0' + i) : s.map[i]);
                Console.Write(i % 3 == 2 ? "\n" : " ");
            }
            Console.WriteLine("Turn: " + s.turn);
        }
        private State ComputerTurn(State s){
            return AlphaBeta(s, 0, int.MinValue, int.MaxValue);
        }
        private State AlphaBeta(State s, int depth, int alpha, int beta)
        {
            nodesVisited++;
            List<State> nextStates = BagOf(s);
            if (nextStates.Count == 0){
                s.val = Utility(s, depth);
                return s;
            }
            bool isMax = s.turn == ai;
            return Best(nextStates, depth, isMax, alpha, beta);
        }
        private State Best(List<State> states, int depth, bool isMax, int alpha, int beta){
            State bestState = states[0];
            int bestVal = isMax ? int.MinValue : int.MaxValue;
            foreach (State child in states){
                int v = AlphaBeta(child, depth + 1, alpha, beta).val;
                if (isMax ? v > bestVal : v < bestVal)
                {
                    bestVal = v;
                    bestState = child;
                }
                if (isMax) alpha = Math.Max(alpha, bestVal);
                else beta = Math.Min(beta, bestVal);
                if (beta <= alpha) break;
            }
            bestState.val = bestVal;
            return bestState;
        }
        private int Utility(State s, int depth){
            if (IsWinner(s.map, (char)ai)) return 10 - depth;
            if (IsWinner(s.map, (char)human)) return depth - 10;
            return 0;
        }
        private List<State> BagOf(State pos){
            var next = new List<State>();
            if (IsWinner(pos.map, 'X') || IsWinner(pos.map, 'O')) return next;
            for (int i = 0; i < pos.map.Length; i++){
                if (pos.map[i] != '-') continue;
                char[] map = (char[])pos.map.Clone();
                map[i] = (char)pos.turn;
                next.Add(new State { map = map, turn = OtherPlayer(pos.turn) });
            }
            return next;
        }
    }
}