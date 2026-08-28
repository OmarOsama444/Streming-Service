import './App.css'
import VideoPlayer from './components/VideoPlayer';

function App() {

  return (
    <div className="min-h-screen bg-gray-900 p-8">
      <VideoPlayer src="http://localhost:9000/videos/segments/5d1de400-e95d-409b-b4eb-36c960f46b5d/hls/master.m3u8" />
    </div>
  )
}

export default App
