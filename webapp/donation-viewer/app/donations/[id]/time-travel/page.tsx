"use client";

import { useState, useEffect } from "react";
import { useParams } from "next/navigation";

interface TimelineEvent {
  version: number;
  type: string;
  timestamp: string;
  summary: string;
}

interface DonationState {
  id: string;
  donorName: string;
  donorEmail?: string;
  amount: number;
  donationType: string;
  comment?: string;
  commentType?: string;
  dedicatedTo?: string;
  isSpecial: boolean;
  isCancelled: boolean;
  cancellationReason?: string;
  createdAt: string;
  cancelledAt?: string;
  currentVersion: number;
}

export default function TimeTravelPage() {
  const params = useParams();
  const donationId = params.id as string;

  const [timeline, setTimeline] = useState<TimelineEvent[]>([]);
  const [currentVersion, setCurrentVersion] = useState(1);
  const [state, setState] = useState<DonationState | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isPlaying, setIsPlaying] = useState(false);

  // Load timeline on mount
  useEffect(() => {
    loadTimeline();
  }, [donationId]);

  // Load state when version changes
  useEffect(() => {
    if (timeline.length > 0) {
      loadStateAtVersion(currentVersion);
    }
  }, [currentVersion, timeline]);

  // Auto-play functionality
  useEffect(() => {
    if (!isPlaying) return;

    const interval = setInterval(() => {
      setCurrentVersion((prev) => {
        if (prev >= timeline.length) {
          setIsPlaying(false);
          return prev;
        }
        return prev + 1;
      });
    }, 1500); // Advance every 1.5 seconds

    return () => clearInterval(interval);
  }, [isPlaying, timeline.length]);

  const loadTimeline = async () => {
    try {
      const response = await fetch(
        `https://localhost:7155/api/donations/${donationId}/timeline`
      );
      const data = await response.json();
      setTimeline(data.events);
      setCurrentVersion(1);
    } catch (error) {
      console.error("Failed to load timeline:", error);
    }
  };

  const loadStateAtVersion = async (version: number) => {
    setIsLoading(true);
    try {
      const response = await fetch(
        `https://localhost:7155/api/donations/${donationId}/time-travel/${version}`
      );
      const data = await response.json();
      setState(data.state);
    } catch (error) {
      console.error("Failed to load state:", error);
    } finally {
      setIsLoading(false);
    }
  };

  const handleSliderChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    setIsPlaying(false);
    setCurrentVersion(parseInt(e.target.value));
  };

  const togglePlayPause = () => {
    if (currentVersion >= timeline.length) {
      setCurrentVersion(1);
    }
    setIsPlaying(!isPlaying);
  };

  if (timeline.length === 0) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <div className="text-center">
          <div className="text-6xl mb-4">⏳</div>
          <p className="text-gray-600">Loading timeline...</p>
        </div>
      </div>
    );
  }

  const currentEvent = timeline[currentVersion - 1];

  return (
    <div className="min-h-screen bg-gray-50 py-8">
      <div className="container mx-auto px-4">
        <div className="mb-8">
          <h1 className="text-4xl font-bold text-gray-900 mb-2">
            🕰️ Time Travel
          </h1>
          <p className="text-gray-600">
            Donation ID: <span className="font-mono text-sm">{donationId}</span>
          </p>
        </div>

        {/* Timeline Controls */}
        <div className="bg-white rounded-lg shadow-lg p-6 mb-8">
          <div className="flex items-center justify-between mb-4">
            <div>
              <h2 className="text-xl font-semibold text-gray-900">
                Event {currentVersion} of {timeline.length}
              </h2>
              <p className="text-sm text-gray-600 mt-1">
                {currentEvent.type} -{" "}
                {new Date(currentEvent.timestamp).toLocaleString()}
              </p>
            </div>

            <button
              onClick={togglePlayPause}
              className="px-6 py-3 bg-blue-600 text-white rounded-lg hover:bg-blue-700 transition flex items-center gap-2"
            >
              {isPlaying ? (
                <>
                  <span>⏸</span> Pause
                </>
              ) : (
                <>
                  <span>▶️</span> Play
                </>
              )}
            </button>
          </div>

          {/* Slider */}
          <div className="relative">
            <input
              type="range"
              min="1"
              max={timeline.length}
              value={currentVersion}
              onChange={handleSliderChange}
              className="w-full h-2 bg-gray-200 rounded-lg appearance-none cursor-pointer accent-blue-600"
            />

            {/* Event markers */}
            <div className="flex justify-between mt-2">
              {timeline.map((event, index) => (
                <div
                  key={index}
                  className={`text-xs ${
                    index + 1 === currentVersion
                      ? "text-blue-600 font-bold"
                      : "text-gray-400"
                  }`}
                  style={{ width: `${100 / timeline.length}%` }}
                >
                  <div
                    className={`w-3 h-3 rounded-full mx-auto mb-1 ${
                      index + 1 <= currentVersion
                        ? "bg-blue-600"
                        : "bg-gray-300"
                    }`}
                  />
                  <div className="text-center truncate">
                    {event.type.replace("Donation", "")}
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>

        {/* Timeline Events List */}
        <div className="grid md:grid-cols-3 gap-8 mb-8">
          <div className="md:col-span-1">
            <div className="bg-white rounded-lg shadow-lg p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-4">
                Event Timeline
              </h3>
              <div className="space-y-3">
                {timeline.map((event, index) => (
                  <div
                    key={index}
                    onClick={() => {
                      setIsPlaying(false);
                      setCurrentVersion(index + 1);
                    }}
                    className={`p-3 rounded-lg cursor-pointer transition ${
                      index + 1 === currentVersion
                        ? "bg-blue-100 border-2 border-blue-500"
                        : index + 1 < currentVersion
                        ? "bg-gray-100 opacity-60"
                        : "bg-gray-50 opacity-40"
                    }`}
                  >
                    <div className="flex items-center gap-2 mb-1">
                      <span className="font-semibold text-sm">
                        {index + 1 <= currentVersion ? "✓" : "○"} V
                        {event.version}
                      </span>
                      <span className="text-xs text-gray-500">
                        {new Date(event.timestamp).toLocaleTimeString()}
                      </span>
                    </div>
                    <div className="text-sm font-medium text-gray-900">
                      {event.type}
                    </div>
                    <div className="text-xs text-gray-600 mt-1">
                      {event.summary}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          </div>

          {/* Current State Display */}
          <div className="md:col-span-2">
            <div className="bg-white rounded-lg shadow-lg p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-4">
                State at Event {currentVersion}
              </h3>

              {isLoading ? (
                <div className="text-center py-12">
                  <div className="text-4xl mb-2">⏳</div>
                  <p className="text-gray-600">Loading state...</p>
                </div>
              ) : state ? (
                <div className="space-y-4">
                  {/* Donation Info */}
                  <div
                    className={`p-6 rounded-lg ${
                      state.isSpecial
                        ? "bg-gradient-to-r from-yellow-50 to-yellow-100 border-2 border-yellow-400"
                        : "bg-gray-50"
                    }`}
                  >
                    <div className="flex items-center justify-between mb-4">
                      <div>
                        <h4 className="text-2xl font-bold text-gray-900">
                          {state.donorName}
                        </h4>
                        {state.donorEmail && (
                          <p className="text-sm text-gray-600">
                            {state.donorEmail}
                          </p>
                        )}
                      </div>
                      {state.isSpecial && (
                        <span className="px-3 py-1 text-sm font-semibold text-yellow-800 bg-yellow-200 rounded-full">
                          ⭐ Special
                        </span>
                      )}
                    </div>

                    <div className="flex items-center gap-4 mb-4">
                      <span className="text-3xl font-bold text-green-600">
                        ${state.amount.toFixed(2)}
                      </span>
                      <span className="px-3 py-1 text-sm bg-white rounded-full">
                        {state.donationType}
                      </span>
                    </div>

                    {state.comment && (
                      <div className="mt-4 p-4 bg-white rounded-lg">
                        <p className="text-sm font-semibold text-gray-700 mb-1">
                          {state.commentType?.replace(/_/g, " ")}
                          {state.dedicatedTo && `: ${state.dedicatedTo}`}
                        </p>
                        <p className="text-gray-800 italic">
                          "{state.comment}"
                        </p>
                      </div>
                    )}

                    {state.isCancelled && (
                      <div className="mt-4 p-4 bg-red-100 border-2 border-red-400 rounded-lg">
                        <p className="text-red-800 font-semibold">
                          ❌ Cancelled
                        </p>
                        {state.cancellationReason && (
                          <p className="text-sm text-red-700 mt-1">
                            Reason: {state.cancellationReason}
                          </p>
                        )}
                      </div>
                    )}

                    <div className="mt-4 text-xs text-gray-500">
                      Created: {new Date(state.createdAt).toLocaleString()}
                    </div>
                  </div>

                  {/* State as JSON */}
                  <details className="bg-gray-50 p-4 rounded-lg">
                    <summary className="cursor-pointer font-semibold text-gray-700">
                      View Raw State (JSON)
                    </summary>
                    <pre className="mt-4 text-xs bg-white p-4 rounded overflow-x-auto">
                      {JSON.stringify(state, null, 2)}
                    </pre>
                  </details>
                </div>
              ) : (
                <p className="text-center text-gray-500 py-12">
                  No state data available
                </p>
              )}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
