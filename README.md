# Escape2D — Multi-Agent Reinforcement Learning in Unity

> **Bachelor's Thesis Project** — Competitive multi-agent Reinforcement Learning (pursuit-evasion) developed with **Unity** and **Unity ML-Agents**.

---

## Overview

**Escape2D** (`Escape2D_2.0`) is a 2D maze-based competitive multi-agent environment built in Unity (`2023.2.19f1`) using **Unity ML-Agents** (`1.0.0`) and **PyTorch** (`2.2.2`).

In each arena, two opposing behaviors compete in real time:
- **Player** *(blue circle)*: must navigate the maze to reach a randomly spawned **Target** *(green square)* while evading capture.
- **Enemy** *(two red circles)*: two agents sharing the same policy that pursue and attempt to intercept the Player before it reaches the Target.

<p align="center">
  <img src="docs/images/environment.png" alt="Escape2D 2.0 Environment" width="420" />
</p>

An on-screen scoreboard tracks the number of successful escapes (**blue**) versus captures (**red**). Pre-trained ONNX models (`Player.onnx` and `Enemy.onnx`) are included so the simulation can be run immediately in inference mode.

---

## Reinforcement Learning Formulation

### Environment & Movement
Agents move continuously through a Pac-Man-style 2D maze (`Movement.cs`) using `Rigidbody2D` and `Physics2D.BoxCast` obstacle detection to queue directional turns smoothly. At the start of each episode, all agents reset to their initial positions and the Target spawns at a randomized position along the outer perimeter corridors.

### Observation Space
Both agents use vector observations (`CollectObservations`):

| Agent | Observations | Total Size |
| :--- | :--- | :---: |
| **Player** (`Player_2.cs`) | Own position `(x, y, z)`, Target position `(x, y, z)`, Enemy 1 position `(x, y, z)`, Enemy 2 position `(x, y, z)`, Euclidean distances to Target, Enemy 1, and Enemy 2 | **15** |
| **Enemy** (`Enemy_2.cs`) | Own position `(x, y, z)`, Player position `(x, y, z)`, Target position `(x, y, z)`, Euclidean distance to Player, Euclidean distance from Player to Target | **11** |

### Action Space
Both behaviors share a **discrete action space of size 5**:
- `0`: Idle / maintain current direction
- `1`: Up
- `2`: Down
- `3`: Left
- `4`: Right

Manual control (**Heuristic** mode) is also supported for testing (`WASD` for the Player, `Arrow Keys` for the Enemy).

### Reward Shaping

| Behavior | Event / Condition | Reward |
| :--- | :--- | :---: |
| **Player** | Reaches Target *(episode ends)* | `SetReward(+1.0)` |
| | Captured by an Enemy *(episode ends)* | `SetReward(-1.0)` |
| | Moves closer to Target | `+0.05` |
| | Does not move closer to Target | `-0.01` |
| | Moves farther from Enemy 1 / Enemy 2 | `+0.03` *(each)* |
| **Enemy** | Captures Player *(episode ends)* | `SetReward(+1.0)` |
| | Player reaches Target *(episode ends)* | `SetReward(-0.5)` |
| | Moves closer to Player | `+0.05` |
| | Does not move closer to Player | `-0.01` |
| | Player moves closer to Target | `-0.001` |
| | Progressive step penalty | `-(1.0 / MaxStep) * (StepCount / 250)` |

---

## Training Setup & Hyperparameters

Training was performed using **Proximal Policy Optimization (PPO)** across **9 parallel training environments** for approximately **3 hours** (`~2.97 hr`). Because each arena contains **2 Enemy agents** and **1 Player agent**, the `Enemy` policy collects twice as many decision steps (**10M steps**) as the `Player` policy (**5M steps**) within the same wall-clock duration.

Full configuration is available in [`config/escape2D_config.yaml`](config/escape2D_config.yaml):

| Parameter | Player | Enemy |
| :--- | :---: | :---: |
| Algorithm | PPO | PPO |
| Network Architecture | 3 layers × 256 hidden units | 2 layers × 256 hidden units |
| Max Steps | `5,000,000` | `10,000,000` |
| Batch Size / Buffer Size | `512` / `5120` | `512` / `5120` |
| Learning Rate | `3.0e-4` (linear decay) | `3.0e-4` (linear decay) |
| Discount Factor (`gamma`) | `0.99` | `0.99` |
| Entropy Coefficient (`beta`) | `5.0e-4` (linear decay) | `5.0e-4` (linear decay) |
| Clip Range (`epsilon`) | `0.2` (linear decay) | `0.2` (linear decay) |
| GAE Lambda (`lambd`) | `0.95` | `0.95` |
| Epochs (`num_epoch`) | `3` | `3` |
| Time Horizon | `512` | `512` |

---

## Training Results & Analysis

The TensorBoard logs from the final training run (`escape2D_2_189`, matching the exported ONNX models) are included in `results/escape2D_2_189/`.

### 1. Cumulative Reward (`Environment/Cumulative Reward`)

The cumulative reward tracks the average episodic return for both behaviors. Plotting against **wall-clock training time** aligns the simultaneous competitive dynamics, while plotting against **steps** reflects the 2:1 step ratio between `Enemy` (10M) and `Player` (5M).

| Cumulative Reward vs. Training Time | Cumulative Reward vs. Training Steps |
| :---: | :---: |
| ![Cumulative Reward vs Time](docs/images/reward_vs_time.png) | ![Cumulative Reward vs Steps](docs/images/reward_vs_steps.png) |

- Because the agents are in direct competition, positive reward peaks for one behavior correspond to negative drops for the other — most visibly around `~0.7 hr` (`~1.3M` Player steps / `~2.5M` Enemy steps), where the Player discovers an effective evasion strategy while Enemy returns dip sharply.
- Subsequently, the Enemy policy adapts and recovers, driving the system toward a more stable competitive equilibrium (`Player` smoothed reward `~+0.65`, `Enemy` smoothed reward `~-1.76`).

### 2. Episode Length (`Environment/Episode Length`)

<p align="center">
  <img src="docs/images/episode_length.png" alt="Episode Length" width="520" />
</p>

- Shows the average number of steps per episode across training time.
- A pronounced temporary spike (`~230–350` steps) occurs during the mid-training adaptation phase, after which episode lengths stabilize around `~75–110` steps as both behaviors converge to decisive trajectories.

### 3. Value Loss (`Losses/Value Loss`)

<p align="center">
  <img src="docs/images/value_loss.png" alt="Value Loss" width="520" />
</p>

- Measures the mean loss of the value function (critic) update, reflecting how accurately the model estimates expected returns for each state.
- Value loss decreases steadily from `~0.30` and stabilizes around `~0.06–0.08` for both behaviors, indicating reliable value estimation despite the non-stationarity inherent to multi-agent training.

### 4. Policy Entropy (`Policy/Entropy`)

<p align="center">
  <img src="docs/images/policy_entropy.png" alt="Policy Entropy" width="520" />
</p>

- Measures the randomness of action selection. Starting near `~1.5` (close to the theoretical maximum $\ln 5 \approx 1.61$ for 5 discrete actions, i.e., nearly uniform exploration), entropy decreases progressively and smoothly down to `0.23` (`Enemy`) and `0.29` (`Player`).
- This confirms a healthy transition from exploration to exploitation without premature policy collapse.

---

## Project Structure

```text
ReinforcementLearning-Escape2D/
├── Assets/
│   ├── Phisics/                  # ZeroFriction 2D physics material
│   ├── Scenes/
│   │   └── Escape2D_2.0/         # Main scene + pre-trained Player.onnx & Enemy.onnx
│   ├── Scripts/
│   │   ├── Player_2.cs           # Player ML-Agent (observations, rewards, heuristic)
│   │   ├── Enemy_2.cs            # Enemy ML-Agent (observations, rewards, heuristic)
│   │   ├── Movement.cs           # Grid-aligned 2D movement & obstacle detection
│   │   └── ScoreManager.cs       # Score UI controller (Points vs. Captured)
│   ├── Sprites/                  # 2D maze and agent sprites
│   └── TextMesh Pro/             # UI font & TMP assets
├── config/
│   └── escape2D_config.yaml      # ML-Agents PPO training configuration
├── docs/
│   └── images/                   # Environment screenshot & TensorBoard plots
├── Packages/
│   └── manifest.json             # Unity package dependencies (see Setup note below)
├── ProjectSettings/              # Unity project configuration (2023.2.19f1)
└── results/
    └── escape2D_2_189/           # TensorBoard event logs & final training metadata
```

---

## Getting Started

### Prerequisites
- **Unity `2023.2.19f1`** (or compatible 2023.2.x version)
- **Unity ML-Agents** (`com.unity.ml-agents` Unity package)
- *(Optional, for retraining or TensorBoard)* **Python 3.10**, `mlagents==1.0.0`, `torch==2.2.2`, `tensorboard`

### Important Setup Note — Local ML-Agents Package Placeholder
In [`Packages/manifest.json`](Packages/manifest.json), the local machine path used during thesis development has been replaced with a placeholder:

```json
"com.unity.ml-agents": "file:<PATH_TO_LOCAL_ML_AGENTS>/com.unity.ml-agents"
```

Before opening the project in Unity, choose one of the following:
1. **Local ML-Agents repository:** clone [Unity-Technologies/ml-agents](https://github.com/Unity-Technologies/ml-agents) (release compatible with `mlagents 1.0.0`) and replace `<PATH_TO_LOCAL_ML_AGENTS>` in `Packages/manifest.json` with your local path.
2. **Unity Package Manager:** remove that line from `Packages/manifest.json`, open the project in Unity, and install **ML Agents** directly from **Window → Package Manager**.

### Running the Pre-Trained Models (Inference)
1. Open the project in Unity Hub (`Unity 2023.2.19f1`).
2. Open `Assets/Scenes/Escape2D_2.0/Escape2D_2.0.unity`.
3. Press **Play** — the scene is already configured to run inference using `Player.onnx` and `Enemy.onnx`.

### Retraining the Agents
From the repository root (with your Python virtual environment activated):

```bash
mlagents-learn config/escape2D_config.yaml --run-id=escape2D_new_run
```

Then press **Play** in the Unity Editor when prompted.

### Viewing TensorBoard Logs
To interactively explore the included training metrics from the thesis run:

```bash
tensorboard --logdir results
```

Then open `http://localhost:6006` in your browser.
