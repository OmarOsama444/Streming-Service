"use client";

import { useEffect, useRef, useState } from "react";
import Hls, { Level } from "hls.js";

interface VideoPlayerProps {
    src: string;
    poster?: string;
}

export default function VideoPlayer({ src, poster }: VideoPlayerProps) {
    const videoRef = useRef<HTMLVideoElement | null>(null);
    const hlsRef = useRef<Hls | null>(null);

    const [levels, setLevels] = useState<Level[]>([]);
    const [currentLevel, setCurrentLevel] = useState<number>(-1); // -1 = auto
    const [activeLevel, setActiveLevel] = useState<number>(-1); // level actually playing (for auto mode display)
    const [isPlaying, setIsPlaying] = useState(false);
    const [showMenu, setShowMenu] = useState(false);

    useEffect(() => {
        const video = videoRef.current;
        if (!video) return;

        if (Hls.isSupported()) {
            const sourceUrl = new URL(src);
            const queryString = sourceUrl.search;
            const hls = new Hls({
                enableWorker: true,
                xhrSetup: (xhr, url) => {
                    const requestUrl = new URL(url);

                    // Don't duplicate the query parameters
                    if (!requestUrl.search) {
                        xhr.open(
                            "GET",
                            `${url}${queryString}`,
                            true
                        );
                    }
                },
            });
            hlsRef.current = hls;

            hls.loadSource(src);
            hls.attachMedia(video);

            hls.on(Hls.Events.MANIFEST_PARSED, (_event, data) => {
                setLevels(data.levels);
            });

            hls.on(Hls.Events.LEVEL_SWITCHED, (_event, data) => {
                setActiveLevel(data.level);
            });

            hls.on(Hls.Events.ERROR, (_event, data) => {
                if (data.fatal) {
                    switch (data.type) {
                        case Hls.ErrorTypes.NETWORK_ERROR:
                            console.error("Fatal network error, trying to recover", data);
                            hls.startLoad();
                            break;
                        case Hls.ErrorTypes.MEDIA_ERROR:
                            console.error("Fatal media error, trying to recover", data);
                            hls.recoverMediaError();
                            break;
                        default:
                            console.error("Unrecoverable HLS error", data);
                            hls.destroy();
                            break;
                    }
                }
            });
        } else if (video.canPlayType("application/vnd.apple.mpegurl")) {
            // Safari native HLS fallback
            video.src = src;
        }

        return () => {
            hlsRef.current?.destroy();
            hlsRef.current = null;
        };
    }, [src]);

    const handleQualityChange = (index: number) => {
        if (hlsRef.current) {
            hlsRef.current.currentLevel = index; // -1 = auto
            setCurrentLevel(index);
        }
        setShowMenu(false);
    };

    const currentLabel =
        currentLevel === -1
            ? levels[activeLevel]
                ? `Auto (${levels[activeLevel].height}p)`
                : "Auto"
            : `${levels[currentLevel]?.height}p`;

    return (
        <>
            <h1>{isPlaying}</h1>
            <div style={{ position: "relative", width: "100%", maxWidth: 960 }}>
                <video
                    ref={videoRef}
                    poster={poster}
                    controls
                    playsInline
                    style={{ width: "100%", display: "block", backgroundColor: "#000" }}
                    onPlay={() => setIsPlaying(true)}
                    onPause={() => setIsPlaying(false)}
                />

                {levels.length > 0 && (
                    <div style={{ position: "absolute", top: 8, right: 8 }}>
                        <button
                            onClick={() => setShowMenu((prev) => !prev)}
                            style={{
                                background: "rgba(0,0,0,0.6)",
                                color: "#fff",
                                border: "none",
                                borderRadius: 4,
                                padding: "4px 8px",
                                fontSize: 12,
                                cursor: "pointer",
                            }}
                        >
                            {currentLabel} ▾
                        </button>

                        {showMenu && (
                            <div
                                style={{
                                    position: "absolute",
                                    top: "100%",
                                    right: 0,
                                    marginTop: 4,
                                    background: "rgba(0,0,0,0.85)",
                                    borderRadius: 4,
                                    overflow: "hidden",
                                    minWidth: 100,
                                }}
                            >
                                <button
                                    onClick={() => handleQualityChange(-1)}
                                    style={menuItemStyle(currentLevel === -1)}
                                >
                                    Auto
                                </button>
                                {levels
                                    .map((level, index) => ({ level, index }))
                                    .sort((a, b) => b.level.height - a.level.height)
                                    .map(({ level, index }) => (
                                        <button
                                            key={index}
                                            onClick={() => handleQualityChange(index)}
                                            style={menuItemStyle(currentLevel === index)}
                                        >
                                            {level.height}p
                                        </button>
                                    ))}
                            </div>
                        )}
                    </div>
                )}
            </div>
        </>
    );
}

function menuItemStyle(active: boolean): React.CSSProperties {
    return {
        display: "block",
        width: "100%",
        padding: "6px 12px",
        background: active ? "rgba(255,255,255,0.15)" : "transparent",
        color: "#fff",
        border: "none",
        fontSize: 12,
        textAlign: "left",
        cursor: "pointer",
    };
}