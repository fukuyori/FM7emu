/*
CoreAudio setup adapted from insidegui/AudioCap, commit
6f609e8ad1b1e11fa0e8edbe91864cb099f00de3.
Copyright (c) 2024 Guilherme Rambo

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

- Redistributions of source code must retain the above copyright notice, this
  list of conditions and the following disclaimer.

- Redistributions in binary form must reproduce the above copyright notice,
  this list of conditions and the following disclaimer in the documentation
  and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
*/

import Foundation
import AudioToolbox
import CoreAudio
import Darwin

struct Failure: Error { let message: String; init(_ message: String) { self.message = message } }
func check(_ s: OSStatus, _ op: String) throws {
    if s != noErr { throw Failure("\(op): OSStatus=\(s) hex=\(String(UInt32(bitPattern: s), radix: 16))") }
}
func read<T>(_ id: AudioObjectID, _ selector: AudioObjectPropertySelector, _ initial: T,
             qualifier: UnsafeRawPointer? = nil, qualifierSize: UInt32 = 0,
             scope: AudioObjectPropertyScope = kAudioObjectPropertyScopeGlobal) throws -> T {
    var address = AudioObjectPropertyAddress(mSelector: selector, mScope: scope,
                                             mElement: kAudioObjectPropertyElementMain)
    var value = initial, size = UInt32(MemoryLayout<T>.size)
    try withUnsafeMutablePointer(to: &value) {
        try check(AudioObjectGetPropertyData(id, &address, qualifierSize, qualifier, &size, $0), "read \(selector)")
    }
    guard size == MemoryLayout<T>.size else { throw Failure("property size mismatch") }
    return value
}
// AudioHardwareBase.h: streams are AudioStreamIDs; virtual ASBD is the IOProc
// format, physical ASBD is the hardware transaction format. Never set either.
func streamIDs(_ device: AudioObjectID, _ scope: AudioObjectPropertyScope) throws -> [AudioObjectID] {
    var address = AudioObjectPropertyAddress(mSelector: kAudioDevicePropertyStreams,
        mScope: scope, mElement: kAudioObjectPropertyElementMain)
    var size: UInt32 = 0
    try check(AudioObjectGetPropertyDataSize(device, &address, 0, nil, &size), "stream list size")
    guard Int(size) % MemoryLayout<AudioObjectID>.size == 0 else { throw Failure("invalid stream list size") }
    if size == 0 { return [] }
    var result = Array(repeating: AudioObjectID(0), count: Int(size) / MemoryLayout<AudioObjectID>.size)
    let expected = size
    try result.withUnsafeMutableBytes {
        try check(AudioObjectGetPropertyData(device, &address, 0, nil, &size, $0.baseAddress!), "stream list")
    }
    guard size == expected else { throw Failure("stream list changed while reading") }
    return result
}
func rateObservation(_ device: AudioObjectID, _ selector: AudioObjectPropertySelector) -> [String: Any] {
    do { return ["value": try read(device, selector, Double(0))] }
    catch { return ["error": String(describing: error)] }
}
func deviceSnapshot(_ device: AudioObjectID) throws -> [String: Any] {
    var result: [String: Any] = ["device": device,
        "nominalSampleRate": rateObservation(device, kAudioDevicePropertyNominalSampleRate),
        "actualSampleRate": rateObservation(device, kAudioDevicePropertyActualSampleRate)]
    for (name, scope) in [("input", kAudioObjectPropertyScopeInput), ("output", kAudioObjectPropertyScopeOutput)] {
        result[name] = try streamIDs(device, scope).enumerated().map { index, id -> [String: Any] in
            ["index": index, "stream": id,
             "virtual": asbd(try read(id, kAudioStreamPropertyVirtualFormat, AudioStreamBasicDescription())),
             "physical": asbd(try read(id, kAudioStreamPropertyPhysicalFormat, AudioStreamBasicDescription()))]
        }
    }
    return result
}
func sameFormat(_ left: AudioStreamBasicDescription, _ right: AudioStreamBasicDescription) -> Bool {
    NSDictionary(dictionary: asbd(left)).isEqual(to: asbd(right))
}
func zeroOutput(_ output: UnsafeMutablePointer<AudioBufferList>) {
    for buffer in UnsafeMutableAudioBufferListPointer(output) {
        if let data = buffer.mData {
            data.initializeMemory(as: UInt8.self, repeating: 0, count: Int(buffer.mDataByteSize))
        }
    }
}
struct PropertyWatch {
    let object: AudioObjectID
    var address: AudioObjectPropertyAddress
    let block: AudioObjectPropertyListenerBlock
}
struct Record {
    var callback = 0, index = 0, buffers = 0, offset = 0, bytes = 0
    var channels: UInt32 = 0
    var now = AudioTimeStamp(), input = AudioTimeStamp(), output = AudioTimeStamp()
}
final class Storage {
    let capacity = 64 * 1024 * 1024, maxRecords = 65536
    let raw: UnsafeMutableRawPointer
    var records: [Record]
    var used = 0, count = 0, callbacks = 0, failure = 0, formatNotifications = 0
    init() {
        raw = .allocate(byteCount: capacity, alignment: 16)
        raw.initializeMemory(as: UInt8.self, repeating: 0, count: capacity)
        records = Array(repeating: Record(), count: maxRecords)
    }
    deinit { raw.deallocate() }
    // Called only on the serial IO queue; no file IO or resizable storage here.
    func ingest(_ now: UnsafePointer<AudioTimeStamp>, _ input: UnsafePointer<AudioBufferList>,
                _ time: UnsafePointer<AudioTimeStamp>, _ output: UnsafePointer<AudioTimeStamp>) {
        guard failure == 0 else { return }
        let list = UnsafeMutableAudioBufferListPointer(UnsafeMutablePointer(mutating: input))
        guard !list.isEmpty else { failure = 2; return }
        for (index, buffer) in list.enumerated() {
            let size = Int(buffer.mDataByteSize)
            guard count < maxRecords, size <= capacity - used else { failure = 1; return }
            guard size > 0, let data = buffer.mData else { failure = 2; return }
            raw.advanced(by: used).copyMemory(from: data, byteCount: size)
            records[count] = Record(callback: callbacks, index: index, buffers: list.count,
                offset: used, bytes: size, channels: buffer.mNumberChannels,
                now: now.pointee, input: time.pointee, output: output.pointee)
            count += 1; used += size
        }
        callbacks += 1
    }
}
func stamp(_ t: AudioTimeStamp) -> [String: Any] {
    ["sampleTime": t.mSampleTime, "hostTime": String(t.mHostTime), "rateScalar": t.mRateScalar,
     "wordClockTime": String(t.mWordClockTime), "flags": t.mFlags.rawValue, "reserved": t.mReserved,
     "smpte": ["subframes": Int(t.mSMPTETime.mSubframes), "subframeDivisor": Int(t.mSMPTETime.mSubframeDivisor),
       "counter": t.mSMPTETime.mCounter, "type": t.mSMPTETime.mType.rawValue, "flags": t.mSMPTETime.mFlags.rawValue,
       "hours": Int(t.mSMPTETime.mHours), "minutes": Int(t.mSMPTETime.mMinutes),
       "seconds": Int(t.mSMPTETime.mSeconds), "frames": Int(t.mSMPTETime.mFrames)]]
}
func asbd(_ f: AudioStreamBasicDescription) -> [String: Any] {
    ["sampleRate": f.mSampleRate, "formatID": f.mFormatID, "formatFlags": f.mFormatFlags,
     "bytesPerPacket": f.mBytesPerPacket, "framesPerPacket": f.mFramesPerPacket,
     "bytesPerFrame": f.mBytesPerFrame, "channelsPerFrame": f.mChannelsPerFrame,
     "bitsPerChannel": f.mBitsPerChannel, "reserved": f.mReserved]
}
@available(macOS 14.2, *)
func capture(pid: pid_t, seconds: Double, destination: URL) throws {
    guard !FileManager.default.fileExists(atPath: destination.path) else { throw Failure("output already exists") }
    try FileManager.default.createDirectory(at: destination, withIntermediateDirectories: false)
    let system = AudioObjectID(kAudioObjectSystemObject)
    let beforeOutput = try read(system, kAudioHardwarePropertyDefaultOutputDevice, AudioObjectID(0))
    let beforeInput = try read(system, kAudioHardwarePropertyDefaultInputDevice, AudioObjectID(0))
    var selectedPID = pid
    let process = try withUnsafePointer(to: &selectedPID) {
        try read(system, kAudioHardwarePropertyTranslatePIDToProcessObject, AudioObjectID(0),
                 qualifier: $0, qualifierSize: UInt32(MemoryLayout<pid_t>.size))
    }
    guard process != kAudioObjectUnknown else { throw Failure("PID has no HAL process object") }
    // SDK CATapDescription.h: device stream index, not AudioStreamID.
    // Reject any physical input streams before creating a tap or aggregate.
    guard try streamIDs(beforeOutput, kAudioObjectPropertyScopeInput).isEmpty else {
        throw Failure("default output has physical input streams; refusing microphone-capable aggregate")
    }
    let outputStreams = try streamIDs(beforeOutput, kAudioObjectPropertyScopeOutput)
    guard outputStreams.count == 1 else { throw Failure("exactly one physical output stream required") }
    let outputUID = try read(beforeOutput, kAudioDevicePropertyDeviceUID, "" as CFString) as String
    let outputBefore = try deviceSnapshot(beforeOutput)
    let selectedVirtual = try read(outputStreams[0], kAudioStreamPropertyVirtualFormat, AudioStreamBasicDescription())
    guard selectedVirtual.mSampleRate == 48000, selectedVirtual.mChannelsPerFrame == 2 else {
        throw Failure("default output stream must already be 48k stereo; no setters are used")
    }
    let description = CATapDescription(processes: [process], deviceUID: outputUID, stream: 0)
    description.uuid = UUID()
    description.isPrivate = true
    description.muteBehavior = .unmuted
    var tap = AudioObjectID(0), aggregate = AudioObjectID(0)
    var io: AudioDeviceIOProcID?
    var started = false
    var cleanupErrors: [String] = []
    let queue = DispatchQueue(label: "fm7emu.capture")
    let storage = Storage()
    var watches: [PropertyWatch] = []
    func watch(_ object: AudioObjectID, _ selector: AudioObjectPropertySelector,
               _ scope: AudioObjectPropertyScope = kAudioObjectPropertyScopeGlobal) throws {
        var address = AudioObjectPropertyAddress(mSelector: selector, mScope: scope,
                                                mElement: kAudioObjectPropertyElementMain)
        let block: AudioObjectPropertyListenerBlock = { _, _ in
            storage.formatNotifications += 1
            if storage.failure == 0 { storage.failure = 3 }
        }
        try check(AudioObjectAddPropertyListenerBlock(object, &address, queue, block), "add format listener")
        watches.append(PropertyWatch(object: object, address: address, block: block))
    }
    func collect(_ status: OSStatus, _ name: String) {
        if status != noErr { cleanupErrors.append("\(name): \(status)") }
    }
    func cleanup() {
        if started { collect(AudioDeviceStop(aggregate, io), "stop"); started = false }
        // Listener blocks and IO blocks share the serial queue. Remove before
        // destroying observed objects; normal completion drains queue afterward.
        for var item in watches {
            collect(AudioObjectRemovePropertyListenerBlock(item.object, &item.address, queue, item.block), "remove format listener")
        }
        watches.removeAll()
        if let proc = io { collect(AudioDeviceDestroyIOProcID(aggregate, proc), "destroy IOProc"); io = nil }
        if aggregate != 0 { collect(AudioHardwareDestroyAggregateDevice(aggregate), "destroy aggregate"); aggregate = 0 }
        if tap != 0 { collect(AudioHardwareDestroyProcessTap(tap), "destroy tap"); tap = 0 }
    }
    defer { cleanup(); for error in cleanupErrors { fputs("cleanup: \(error)\n", stderr) } }
    try check(AudioHardwareCreateProcessTap(description, &tap), "create tap")
    let format = try read(tap, kAudioTapPropertyFormat, AudioStreamBasicDescription())
    guard format.mFormatID == kAudioFormatLinearPCM, format.mBytesPerFrame > 0 else { throw Failure("linear PCM required") }
    guard sameFormat(format, selectedVirtual) else { throw Failure("device-stream tap differs from selected output virtual ASBD") }
    // AudioHardware.h: main subdevice is the aggregate time source. A physical
    // output UID is NOT an AudioClockDevice UID; do not use ClockDeviceKey.
    guard try streamIDs(beforeOutput, kAudioObjectPropertyScopeInput).isEmpty else {
        throw Failure("physical input streams appeared before aggregate creation")
    }
    let composition: [String: Any] = [
        kAudioAggregateDeviceNameKey: "FM7emu diagnostic \(pid)", kAudioAggregateDeviceUIDKey: UUID().uuidString,
        kAudioAggregateDeviceIsPrivateKey: true,
        kAudioAggregateDeviceMainSubDeviceKey: outputUID,
        kAudioAggregateDeviceSubDeviceListKey: [[kAudioSubDeviceUIDKey: outputUID,
                                                kAudioSubDeviceDriftCompensationKey: false]],
        kAudioAggregateDeviceIsStackedKey: false, kAudioAggregateDeviceTapAutoStartKey: false,
        kAudioAggregateDeviceTapListKey: [[kAudioSubTapUIDKey: description.uuid.uuidString,
                                         kAudioSubTapDriftCompensationKey: false]]]
    try check(AudioHardwareCreateAggregateDevice(composition as CFDictionary, &aggregate), "create aggregate")
    let aggregateInputs = try streamIDs(aggregate, kAudioObjectPropertyScopeInput)
    guard aggregateInputs.count == 1 else { throw Failure("aggregate must have exactly the tap input stream") }
    let inputFormat = try read(aggregateInputs[0], kAudioStreamPropertyVirtualFormat, AudioStreamBasicDescription())
    guard sameFormat(format, inputFormat) else { throw Failure("aggregate input virtual ASBD differs from tap ASBD") }
    let aggregateBefore = try deviceSnapshot(aggregate)
    let mainClock = try read(aggregate, kAudioAggregateDevicePropertyMainSubDevice, "" as CFString) as String
    guard mainClock == outputUID else { throw Failure("aggregate main subdevice differs from requested output") }
    try watch(tap, kAudioTapPropertyFormat)
    for id in [outputStreams[0], aggregateInputs[0]] {
        try watch(id, kAudioStreamPropertyVirtualFormat)
        try watch(id, kAudioStreamPropertyPhysicalFormat)
    }
    for id in [beforeOutput, aggregate] {
        try watch(id, kAudioDevicePropertyNominalSampleRate)
        try watch(id, kAudioDevicePropertyStreams, kAudioObjectPropertyScopeInput)
        try watch(id, kAudioDevicePropertyStreams, kAudioObjectPropertyScopeOutput)
    }
    try watch(aggregate, kAudioAggregateDevicePropertyMainSubDevice)
    try watch(system, kAudioHardwarePropertyDefaultInputDevice)
    try watch(system, kAudioHardwarePropertyDefaultOutputDevice)
    guard sameFormat(format, try read(aggregateInputs[0], kAudioStreamPropertyVirtualFormat, AudioStreamBasicDescription())) else {
        throw Failure("aggregate input format changed during listener setup")
    }
    try check(AudioDeviceCreateIOProcIDWithBlock(&io, aggregate, queue) { now, input, time, physicalOutput, output in
        zeroOutput(physicalOutput)
        storage.ingest(now, input, time, output)
    }, "create IOProc")
    let done = DispatchSemaphore(value: 0)
    signal(SIGINT, SIG_IGN); signal(SIGTERM, SIG_IGN)
    let signals = [SIGINT, SIGTERM].map { number -> DispatchSourceSignal in
        let source = DispatchSource.makeSignalSource(signal: number, queue: .global())
        source.setEventHandler { done.signal() }; source.resume(); return source
    }
    defer { for source in signals { source.cancel() } }
    try check(AudioDeviceStart(aggregate, io), "start capture")
    started = true
    print("CAPTURE-STARTED")
    fflush(stdout)
    _ = done.wait(timeout: .now() + seconds)
    let finalFormat = try read(tap, kAudioTapPropertyFormat, AudioStreamBasicDescription())
    let finalInputs = try streamIDs(aggregate, kAudioObjectPropertyScopeInput)
    guard finalInputs == aggregateInputs else { throw Failure("aggregate input stream list changed") }
    let finalInputFormat = try read(finalInputs[0], kAudioStreamPropertyVirtualFormat, AudioStreamBasicDescription())
    let aggregateAfter = try deviceSnapshot(aggregate)
    let outputAfter = try deviceSnapshot(beforeOutput)
    let finalMainClock = try read(aggregate, kAudioAggregateDevicePropertyMainSubDevice, "" as CFString) as String
    let inputFormatUnchanged = mainClock == finalMainClock && sameFormat(format, finalInputFormat) && sameFormat(inputFormat, finalInputFormat)
    cleanup()
    queue.sync {} // Drain callbacks before reading or releasing storage.
    let afterOutput = try read(system, kAudioHardwarePropertyDefaultOutputDevice, AudioObjectID(0))
    let afterInput = try read(system, kAudioHardwarePropertyDefaultInputDevice, AudioObjectID(0))
    let formatUnchanged = NSDictionary(dictionary: asbd(format)).isEqual(to: asbd(finalFormat))
    let success = formatUnchanged && inputFormatUnchanged && storage.failure == 0 && storage.callbacks > 0 && cleanupErrors.isEmpty
        && beforeOutput == afterOutput && beforeInput == afterInput
    let metadata: [String: Any] = ["pid": pid, "processObject": process, "requestedSeconds": seconds,
        "tapKind": "deviceStreamOfProcesses", "tapDeviceUID": outputUID, "tapStreamIndex": 0,
        "aggregateClock": "defaultOutputMainSubDevice", "tapDriftCompensation": false,
        "aggregateMainSubDeviceUID": mainClock, "aggregateFinalMainSubDeviceUID": finalMainClock,
        "formatNotifications": storage.formatNotifications,
        "physicalOutputZeroed": true, "format": asbd(format),
        "aggregateInputFormat": asbd(inputFormat), "aggregateInputFinalFormat": asbd(finalInputFormat),
        "aggregateInputFormatUnchanged": inputFormatUnchanged,
        "outputDeviceBefore": outputBefore, "outputDeviceAfter": outputAfter,
        "aggregateBefore": aggregateBefore, "aggregateAfter": aggregateAfter,
        "finalFormat": asbd(finalFormat), "formatUnchanged": formatUnchanged, "defaultOutputUID": outputUID, "rawBytes": storage.used,
        "callbacks": storage.callbacks, "storageFailure": storage.failure,
        "storageFailureMeaning": "0=none, 1=overflow, 2=null/empty buffer, 3=format/rate/stream/device notification",
        "defaultOutputBefore": beforeOutput, "defaultOutputAfter": afterOutput,
        "defaultInputBefore": beforeInput, "defaultInputAfter": afterInput,
        "cleanupErrors": cleanupErrors, "captureCompleted": success,
        "records": storage.records.prefix(storage.count).map { r -> [String: Any] in
            ["callback": r.callback, "buffer": r.index, "buffers": r.buffers, "offset": r.offset,
             "bytes": r.bytes, "channels": r.channels, "now": stamp(r.now),
             "inputTime": stamp(r.input), "outputTime": stamp(r.output)]
        }]
    try Data(bytes: storage.raw, count: storage.used).write(to: destination.appendingPathComponent("buffers.raw"))
    guard JSONSerialization.isValidJSONObject(metadata) else { throw Failure("capture metadata is not valid JSON") }
    try JSONSerialization.data(withJSONObject: metadata, options: [.prettyPrinted, .sortedKeys])
        .write(to: destination.appendingPathComponent("capture.json"))
    guard success else { throw Failure("capture failed; inspect capture.json") }
    print("Saved raw capture; PCM equivalence has NOT been evaluated: \(destination.path)")
}
let arguments = Array(CommandLine.arguments.dropFirst())
if arguments == ["--self-test"] {
    let outputMemory = UnsafeMutableRawPointer.allocate(byteCount: 64, alignment: 16)
    outputMemory.initializeMemory(as: UInt8.self, repeating: 0x7f, count: 64)
    var outputList = AudioBufferList(mNumberBuffers: 1,
        mBuffers: AudioBuffer(mNumberChannels: 2, mDataByteSize: 64, mData: outputMemory))
    withUnsafeMutablePointer(to: &outputList) { zeroOutput($0) }
    let outputZeroed = UnsafeRawBufferPointer(start: outputMemory, count: 64).allSatisfy { $0 == 0 }
    outputMemory.deallocate()
    guard outputZeroed else { fputs("Physical output zeroing self-test failed\n", stderr); exit(1) }
    let metadata: [String: Any] = ["timestamp": stamp(AudioTimeStamp()), "format": asbd(AudioStreamBasicDescription())]
    guard JSONSerialization.isValidJSONObject(metadata),
          (try? JSONSerialization.data(withJSONObject: metadata)) != nil else {
        fputs("Metadata serialization self-test failed\n", stderr)
        exit(1)
    }
    print("METADATA-SELF-TEST-OK")
    exit(0)
}
if arguments == ["--help"] {
    print("Usage: macos-audio-tap --pid PID --seconds SECONDS --output NEW_DIRECTORY\n       macos-audio-tap --self-test\nRequires macOS 14.2+. Capture may request system audio permission.\nCaptures the specified HAL process on default output stream 0. Uses that output as aggregate main clock. Rejects physical input streams. Aggregate output is zeroed.\nDuration: >0 and <=30 seconds; memory: 64 MiB/65536 buffer records.\nSaves unconverted buffer bytes and timestamps; does not judge PCM equality.\n--self-test checks metadata serialization and synthetic output zeroing without opening capture.")
    exit(0)
}
do {
    guard arguments.count == 6, arguments[0] == "--pid", arguments[2] == "--seconds", arguments[4] == "--output",
          let pid = Int32(arguments[1]), pid > 0, let seconds = Double(arguments[3]),
          seconds.isFinite, seconds > 0, seconds <= 30, !arguments[5].isEmpty else { throw Failure("Invalid arguments. Use --help.") }
    guard #available(macOS 14.2, *) else { throw Failure("macOS 14.2+ required") }
    try capture(pid: pid, seconds: seconds, destination: URL(fileURLWithPath: arguments[5], isDirectory: true))
} catch {
    fputs("macos-audio-tap: \(error)\n", stderr)
    exit(1)
}
