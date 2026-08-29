import './App.css'
import VideoPlayer from './components/VideoPlayer';

function App() {

  return (

    <div className="min-h-screen bg-gray-900 p-8">
      <VideoPlayer src="http://localhost:8080/videos/segments/563a03da-c083-44f8-9230-6774777a5567/hls/master.m3u8?expires=1787992773&token=TXNxG5BVJRO7gy5R67H8dQ" />
    </div>
  )

}

export default App
