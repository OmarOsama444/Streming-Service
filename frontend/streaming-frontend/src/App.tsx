import './App.css'
import VideoPlayer from './components/VideoPlayer';

function App() {

  return (

    <div className="min-h-screen bg-gray-900 p-8">
      <VideoPlayer src="http://localhost:8080/videos/segments/82eac1c9-713c-4b5e-a6f1-3599a1fdd812/hls/master.m3u8?expires=1788034000&token=aJrRIi03X47pjQuaUafJBg" />
    </div>
  )

}

export default App
