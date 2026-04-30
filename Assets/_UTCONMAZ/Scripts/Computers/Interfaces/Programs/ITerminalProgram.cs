public interface ITerminalProgram {
    bool IsFinished { get; }
    void Start();
    void Update(float deltaTime);
    string GetFrame();
}
