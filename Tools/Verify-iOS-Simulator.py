#!/usr/bin/env python3
"""시뮬레이터 ARM64 실행 파일의 HealthKit entitlement 누락을 빌드 직후 검출한다."""
import plistlib
import struct
import sys
from pathlib import Path


def verify(executable):
    binary = Path(executable).read_bytes()
    if struct.unpack_from('<I', binary)[0] != 0xFEEDFACF:
        raise ValueError('ARM64 Mach-O 실행 파일이 아닙니다.')
    command_count = struct.unpack_from('<I', binary, 16)[0]
    cursor = 32
    for _ in range(command_count):
        command, command_size = struct.unpack_from('<II', binary, cursor)
        if command == 0x19:
            section_count = struct.unpack_from('<I', binary, cursor + 64)[0]
            for index in range(section_count):
                section = cursor + 72 + index * 80
                if binary[section:section + 16].split(b'\0')[0] != b'__entitlements':
                    continue
                size = struct.unpack_from('<Q', binary, section + 40)[0]
                offset = struct.unpack_from('<I', binary, section + 48)[0]
                entitlements = plistlib.loads(binary[offset:offset + size].rstrip(b'\0'))
                if entitlements.get('com.apple.developer.healthkit') is True:
                    print('HealthKit 시뮬레이터 entitlement 검증 통과')
                    return
                raise ValueError('HealthKit entitlement가 활성화되지 않았습니다.')
        cursor += command_size
    raise ValueError('시뮬레이터 entitlement 섹션이 없습니다. 서명을 생략했는지 확인하세요.')


if __name__ == '__main__':
    verify(sys.argv[1])
